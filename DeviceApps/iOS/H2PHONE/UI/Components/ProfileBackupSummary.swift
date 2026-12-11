import SwiftUI

struct ProfileBackupSummary: View {
    let profile: DeviceProfile

    var body: some View {
        HStack(spacing: 4) {
            Image(systemName: "externaldrive.fill")
            Text("Backup: \(profile.backupCount) app • \(profile.backupBytes?.h2Size ?? "Chưa xác định")")
                .lineLimit(1)
                .minimumScaleFactor(0.75)
        }
        .font(.caption)
        .foregroundStyle(Palette.blue)
    }
}
