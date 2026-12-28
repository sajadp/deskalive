import SwiftUI

struct SoundPicker: View {
    @ObservedObject var store:Store
    @ObservedObject var audio:AuroraSound
    var body: some View {
        let fa=store.fa
        VStack(alignment:.leading,spacing:4) {
            HStack {
                Picker(fa ? "صدا" : "Sound",selection:$store.soundMode) {
                    Text(fa ? "خاموش" : "Off").tag(0)
                    Text(fa ? "صدای مک" : "Mac audio").tag(1)
                    Text(fa ? "میکروفون" : "Microphone").tag(3)
                    Text(fa ? "هر دو" : "Both").tag(2)
                }.frame(maxWidth:218)
                Slider(value:$store.selection.strength).help(fa ? "شدت نور" : "Light intensity")
                if store.soundMode != 0 {
                    TimelineView(.periodic(from:.now,by:0.1)) { _ in
                        let v=audio.level
                        HStack(alignment:.bottom,spacing:3) {
                            ForEach([v.low,v.mid,v.high].indices,id:\.self) { i in
                                Capsule().fill(Color.accentColor)
                                    .frame(width:8,height:CGFloat(3+17*[v.low,v.mid,v.high][i]))
                            }
                        }.frame(height:21,alignment:.bottom)
                    }.help(fa ? "بم، میانی، زیر" : "Bass, middle, treble")
                }
            }
            Text(message).font(.caption).foregroundColor(.secondary).lineLimit(2)
        }
    }
    var message:String {
        if audio.system == .blocked {return store.local("Allow Screen & System Audio Recording, then reopen. Or use the microphone.","مجوز صدای سیستم و صفحه را بده و برنامه را دوباره باز کن، یا میکروفون را انتخاب کن.")}
        if audio.room == .blocked {return store.local("Microphone unavailable. Check Privacy & Security.","میکروفون در دسترس نیست. مجوز آن را در تنظیمات مک بررسی کن.")}
        if store.soundMode == 0 {return store.local("Choose a sound source. Mac audio requires screen & system audio permission.","منبع صدا را انتخاب کن. برای صدای مک مجوز صفحه و صدای سیستم لازم است.")}
        return store.local("Three bands control light. Audio stays in memory on this Mac.","بم، میانی و زیر نور را تغییر می‌دهند. صدا ذخیره یا ارسال نمی‌شود.")
    }
}
