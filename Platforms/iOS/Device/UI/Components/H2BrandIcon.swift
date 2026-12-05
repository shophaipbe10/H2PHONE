import SwiftUI
import UIKit

struct H2BrandIcon: View {
    private var bundledImage: UIImage? {
        guard let path = Bundle.main.path(forResource: "Icon-1024", ofType: "png") else { return nil }
        return UIImage(contentsOfFile: path)
    }

    var body: some View {
        Group {
            if let bundledImage {
                Image(uiImage: bundledImage).resizable().scaledToFill()
            } else {
                Image(systemName: "cat.fill")
                    .resizable().scaledToFit().padding(5)
                    .foregroundStyle(.white).background(Palette.blue)
            }
        }
    }
}
