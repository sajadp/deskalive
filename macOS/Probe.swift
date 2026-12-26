import AppKit
import Darwin

// Sample the actual AppKit preview process. No real pointer events are sent,
// no desktop settings are applied and no outside window is inspected.
final class Probe {
    let store: Store
    let panel: NSWindow
    init(_ s:Store, _ w:NSWindow) {store = s;panel = w}
    func cpu() -> Double {
        var info = rusage()
        getrusage(RUSAGE_SELF,&info)
        let seconds = Double(info.ru_utime.tv_sec + info.ru_stime.tv_sec)
        return seconds + Double(info.ru_utime.tv_usec + info.ru_stime.tv_usec) / 1000000
    }
    func rssMiB() -> Double {
        var info = mach_task_basic_info()
        var count = mach_msg_type_number_t(MemoryLayout.size(ofValue:info)/MemoryLayout<integer_t>.size)
        let result = withUnsafeMutablePointer(to:&info) { ptr in
            ptr.withMemoryRebound(to:integer_t.self,capacity:Int(count)) { raw in
                task_info(mach_task_self_,task_flavor_t(MACH_TASK_BASIC_INFO),raw,&count)
            }
        }
        return result == KERN_SUCCESS ? Double(info.resident_size)/1048576 : -1
    }
    let phases = ["idle","pointer","paused","hidden"]
    var log = "preview,state,seconds,frame_updates,process_cpu_one_core_percent,end_rss_mib\n"
    func run(_ index:Int = 0) {
        guard index < phases.count else {
            try! log.write(toFile:"Evidence/performance.csv",atomically:true,encoding:.utf8)
            print(log)
            runPet()
            return
        }
        store.preview.synthetic = index == 1
        store.setPaused(index == 2)
        if index == 3 { panel.orderOut(nil) }
        store.refresh()
        DispatchQueue.main.asyncAfter(deadline:.now()+(index == 0 ? 3.5 : 1.2)) {
            let start = ProcessInfo.processInfo.systemUptime
            let frames = self.store.preview.updates
            let base = self.cpu()
            DispatchQueue.main.asyncAfter(deadline:.now()+5) {
                let elapsed = ProcessInfo.processInfo.systemUptime-start
                let percent = (self.cpu()-base)*100/elapsed
                let total = self.store.preview.updates-frames
                self.log += String(format:"Aurora,%@,%.2f,%d,%.2f,%.2f\n",
                                   self.phases[index],elapsed,total,percent,self.rssMiB())
                if index >= 2 && total > 0 {fatalError("Rendering during pause or hiding")}
                if index < 2 && total == 0 {fatalError("No visible frames during measurement")}
                self.run(index+1)
            }
        }
    }

    // Sample one actual panel with synthetic motion on the ephemeral runner.
    // Use fixed stages so each cost can be compared with the hidden baseline.
    private let pet = CompanionActor()!
    private var petPanel: CompanionPanel?
    private var petTimer: Timer?
    private var petLog = "stage,seconds,ticks,one_core_cpu_percent,end_rss_mib,window_moves,drawings\n"
    private func runPet(_ i: Int = 0) {
        let names = ["off","idle","pointer","eco","offAfter"]
        guard i < names.count else {
            try! petLog.write(toFile:"Evidence/pets-performance.csv",atomically:true,encoding:.utf8)
            print(petLog)
            exit(0)
        }
        let area = NSScreen.screens.first!.visibleFrame
        let bounds = CGRect(origin:.zero,size:area.size)
        let plan = Budget(eco:i == 3)
        let settings = PetSettings(enabled:true)
        let rate = i == 0 || i == 4 ? 0 : (i == 1 ? min(20,plan.petRate) : plan.petRate)
        var frames = 0
        var time = ProcessInfo.processInfo.systemUptime
        if rate > 0 {
            if petPanel == nil {petPanel = CompanionPanel()}
            let t = Timer(timeInterval:1/Double(rate),repeats:true) { _ in
                let now = ProcessInfo.processInfo.systemUptime
                let p = CGPoint(x:bounds.midX+(i>1 ? 190*cos(now*3) : 0),y:bounds.midY)
                let pose = self.pet.advance(p,bounds,now-time,unit:1)
                time = now
                self.petPanel!.present(self.pet,pose,area,2,settings,plan,at:now,
                                       moving:i > 1 || pose.active,force:false)
                frames += 1
            }
            petTimer = t
            RunLoop.main.add(t,forMode:.common)
        } else { petPanel?.close();petPanel = nil }
        DispatchQueue.main.asyncAfter(deadline:.now()+0.7) {
            let baseFrames = frames, started = ProcessInfo.processInfo.systemUptime, base = self.cpu()
            let moves = self.petPanel?.relocations ?? 0
            let initial = self.petPanel?.drawings ?? 0
            DispatchQueue.main.asyncAfter(deadline:.now()+3) {
                let elapsed = ProcessInfo.processInfo.systemUptime-started
                let cpu = 100*(self.cpu()-base)/elapsed
                self.petTimer?.invalidate();self.petTimer = nil
                let count = frames-baseFrames
                precondition(rate==0 ? count==0 : count>0)
                let drawn = (self.petPanel?.drawings ?? 0)-initial
                precondition(rate==0 ? drawn==0 : drawn>0 && drawn<=count)
                self.petLog += String(format:"%@,%.2f,%d,%.2f,%.2f,%d,%d\n",names[i],elapsed,count,cpu,self.rssMiB(),
                                      (self.petPanel?.relocations ?? 0)-moves,drawn)
                self.runPet(i+1)
            }
        }
    }
}
