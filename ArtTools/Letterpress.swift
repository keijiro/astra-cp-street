// macOS. Draw the enamel type and neon stencil sheet at four times display size.
// Run from the Unity project root with swift ArtTools/Letterpress.swift.
import AppKit

let size = 2048
let image = NSImage(size: NSSize(width:size, height:size))
image.lockFocus()
NSColor.black.setFill()
NSRect(x:0,y:0,width:size,height:size).fill()
func label(_ str: String, _ x: CGFloat, _ y: CGFloat, _ font: String, _ pt: CGFloat) {
    let attrs: [NSAttributedString.Key:Any] = [.font:NSFont(name:font,size:pt) ?? NSFont.systemFont(ofSize:pt), .foregroundColor:NSColor.white]
    let d = (str as NSString).size(withAttributes:attrs)
    (str as NSString).draw(at:NSPoint(x:x-d.width/2,y:y-d.height/2),withAttributes:attrs)
}
let kana = "夜の果て夢じゃないここにいる酒場空工またどかで猫路地東口雨電気街屋台中華食堂氷音楽出口市場珈琲月見通り営餃子階段立入禁止危険注意高圧湯"
for (i,c) in kana.enumerated() {
    label(String(c),CGFloat((i%16)*128+64),CGFloat(1984-i/16*128),"HiraginoSans-W3",110)
}
let plates = ["BAR","03","KAZE","A7","R-12","HOTEL","24 H","TOYO","2F","B-06","COFFEE","N° 07","MARKET","SERVICE","EAST","OPEN","MIZU","RADIO","¥ 500","18:00","RAMEN","EXIT","C-21","08","NO PARKING","P  →","JUNCTION","TOKYO","NEKO","04","HIFI","LIFT"]
for (i,s) in plates.enumerated() {
    label(s,CGFloat(i%4*512+256),CGFloat(1344-i/4*178),i==0 ? "HelveticaNeue-Light":"HelveticaNeue-CondensedBold",min(166,850/CGFloat(s.count)))
}
image.unlockFocus()
let data = NSBitmapImageRep(data:image.tiffRepresentation!)!.representation(using:.png,properties:[:])!
try data.write(to:URL(fileURLWithPath:"Assets/AfterRain/Art/Letterpress.png"))
