import SwiftUI

struct PhoneGlyph: View {
    var body: some View {
        ZStack {
            RoundedRectangle(cornerRadius: 10)
                .fill(LinearGradient(colors: [Color(red: 0.16, green: 0.42, blue: 0.86), Color(red: 0.72, green: 0.83, blue: 1)], startPoint: .topLeading, endPoint: .bottomTrailing))
            RoundedRectangle(cornerRadius: 10).stroke(Palette.ink, lineWidth: 2)
            Image(systemName: "apple.logo").foregroundStyle(.white)
        }
        .frame(width: 42, height: 76)
    }
}
