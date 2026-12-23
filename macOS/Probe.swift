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
            exit(0)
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
}
