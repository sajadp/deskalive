import AppKit
import AVFoundation
import ScreenCaptureKit
import CoreMedia

// Only three short-lived energy envelopes cross the audio/render boundary.
struct Spectrum {
    var low = 0.0, mid = 0.0, high = 0.0
    var peak:Double { max(low,mid,high) }
    func combined(_ v:Spectrum) -> Spectrum {
        Spectrum(low:max(low,v.low),mid:max(mid,v.mid),high:max(high,v.high))
    }
    func scale(_ factor:Double) -> Spectrum {
        Spectrum(low:min(1,low*factor),mid:min(1,mid*factor),high:min(1,high*factor))
    }
}

final class BandMeter {
    private let lock = NSLock()
    private var stamp = -10.0, floor = 0.006
    private var last = Spectrum()
    private var bass = 0.0, bottom = 0.0, treble = 0.0, top = 0.0
    func read(_ now:Double) -> Spectrum {
        lock.lock(); defer {lock.unlock()}
        return last.scale(exp(-max(0,now-stamp-0.032)*12))
    }
    func feed(_ input:UnsafePointer<Float>,_ count:Int,_ stride:Int,_ rate:Double,_ now:Double) {
        guard count > 0 && stride > 0 && rate > 0 else {return}
        let a = 1-exp(-2*Double.pi*220/rate), b = 1-exp(-2*Double.pi*2400/rate)
        var lo=0.0, mi=0.0, hi=0.0
        for i in 0..<count {
            let raw = Double(input[i*stride])
            let x = raw.isFinite ? min(1,max(-1,raw)) : 0
            bass += (x-bass)*a; bottom += (bass-bottom)*a
            treble += (x-treble)*b; top += (treble-top)*b
            lo += bottom*bottom; mi += (top-bottom)*(top-bottom); hi += (x-treble)*(x-treble)
        }
        let rms = Spectrum(low:sqrt(lo/Double(count)),mid:sqrt(mi/Double(count)),high:1.55*sqrt(hi/Double(count)))
        lock.lock();defer{lock.unlock()}
        let dt = min(0.25,max(0.002,now-stamp))
        floor = max(0.008,rms.peak,floor*exp(-dt*1.25))
        func band(_ x:Double,_ old:Double) -> Double {
            let value = pow(min(1,max(0,x-0.00055)/(0.007+floor*1.01)),0.85)
            return max(value,old*exp(-dt*11))
        }
        last = Spectrum(low:band(rms.low,last.low),mid:band(rms.mid,last.mid),high:band(rms.high,last.high))
        stamp = now
    }
}

private final class OutputMeter:NSObject, SCStreamOutput, SCStreamDelegate {
    let meter = BandMeter()
    var failure:(()->Void)?
    func stream(_ stream:SCStream,didStopWithError error:Error) {
        DispatchQueue.main.async { [weak self] in self?.failure?() }
    }
    func stream(_ stream:SCStream,didOutputSampleBuffer sample:CMSampleBuffer,of type:SCStreamOutputType){
        guard type == .audio, sample.isValid else {return}
        try? sample.withAudioBufferList { buffers, _ in
            guard let format = sample.formatDescription?.audioStreamBasicDescription,
                  format.mFormatFlags & kAudioFormatFlagIsFloat != 0,format.mBitsPerChannel == 32,
                  let channel = buffers.first, let raw=channel.mData else {return}
            let stride = max(1,Int(channel.mNumberChannels))
            let count = min(sample.numSamples,Int(channel.mDataByteSize)/4/stride)
            self.meter.feed(raw.assumingMemoryBound(to:Float.self),count,stride,format.mSampleRate,ProcessInfo.processInfo.systemUptime)
        }
    }
}

final class AuroraSound:ObservableObject {
    enum Status { case idle, opening, live, blocked }
    @Published private(set) var system:Status = .idle
    @Published private(set) var room:Status = .idle
    private var mode=0, generation=0
    private var stream:SCStream?
    private var engine:AVAudioEngine?
    private var output:OutputMeter?
    private var mic:BandMeter?
    private let queue = DispatchQueue(label:"DeskAlive.Aurora.output",qos:.userInitiated)
    var level:Spectrum {
        let now=ProcessInfo.processInfo.systemUptime
        let a=output?.meter.read(now) ?? Spectrum()
        return a.combined(mic?.read(now) ?? Spectrum())
    }
    func configure(_ desired:Int) {
        guard mode != desired else {return}
        generation += 1
        let token=generation
        mode=desired
        if let old=stream {old.stopCapture(completionHandler:{ _ in }) }
        stream=nil;output=nil
        if let old=engine {old.stop();old.inputNode.removeTap(onBus:0)}
        engine=nil;mic=nil
        system = .idle;room = .idle
        if desired==0 {return}
        if desired==1 || desired==2 {
            system = .opening
            Task { @MainActor [weak self] in await self?.startSystem(token) }
        }
        if desired==2 || desired==3 {
            room = .opening
            AVCaptureDevice.requestAccess(for:.audio){ [weak self] allowed in
                DispatchQueue.main.async {
                    guard let self=self, self.generation==token else {return}
                    if allowed {self.startMic()} else {self.room = .blocked}
                }
            }
        }
    }
    @MainActor private func startSystem(_ token:Int) async {
        do {
            guard generation==token else {return}
            let content=try await SCShareableContent.excludingDesktopWindows(true,onScreenWindowsOnly:true)
            guard generation==token else {return}
            guard let display=content.displays.first else {system = .blocked;return}
            let config=SCStreamConfiguration()
            config.width=32;config.height=32;config.queueDepth=3
            config.minimumFrameInterval=CMTime(value:1,timescale:1)
            config.capturesAudio=true;config.excludesCurrentProcessAudio=true
            config.sampleRate=48000;config.channelCount=1
            let filter=SCContentFilter(display:display,excludingWindows:[])
            let sink=OutputMeter()
            let source=SCStream(filter:filter,configuration:config,delegate:sink)
            sink.failure={ [weak self] in
                guard let self=self,self.generation==token else {return}
                self.system = .blocked;self.stream=nil;self.output=nil
            }
            // No screen output is registered.
            try source.addStreamOutput(sink,type:.audio,sampleHandlerQueue:queue)
            output=sink;stream=source
            try await source.startCapture()
            guard generation==token && stream === source else {try? await source.stopCapture();return}
            system = .live
        } catch {
            if generation==token {system = .blocked;stream=nil;output=nil}
        }
    }
    private func startMic(){
        let engine=AVAudioEngine(), meter=BandMeter()
        let input=engine.inputNode
        let format=input.outputFormat(forBus:0)
        guard format.channelCount>0,format.sampleRate>0 else {room = .blocked;return}
        input.installTap(onBus:0,bufferSize:512,format:format){ buffer,_ in
            if let samples=buffer.floatChannelData {
                meter.feed(samples[0],Int(buffer.frameLength),Int(buffer.stride),buffer.format.sampleRate,ProcessInfo.processInfo.systemUptime)
            }
        }
        do {
            try engine.start();self.engine=engine;mic=meter;room = .live
        } catch {input.removeTap(onBus:0);room = .blocked}
    }
}
