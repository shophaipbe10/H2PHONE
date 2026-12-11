include $(THEOS)/makefiles/common.mk

APPLICATION_NAME = H2PHONE
H2PHONE_FILES = main.m H2AppDelegate.m H2ConfigManager.m H2Logger.m H2InstalledAppService.m H2ProfileActivationService.m H2ProxyConfigService.m H2TunnelManager.m H2AppDataBackupTypes.m H2AppContainerResolver.m H2AppProcessController.m H2AppDataBackupService.m
H2PHONE_SWIFT_FILES = \
    ../UI/App/H2App.swift \
    ../UI/App/H2RootViewControllerFactory.swift \
    ../UI/Components/H2BrandIcon.swift \
    ../UI/Components/H2Card.swift \
    ../UI/Components/PhoneGlyph.swift \
    ../UI/Components/ProfileBackupSummary.swift \
    ../UI/Components/StatusBadge.swift \
    ../UI/Core/DesignSystem.swift \
    ../UI/Core/DisplayFormatters.swift \
    ../UI/Core/H2Message.swift \
    ../UI/Core/H2Store.swift \
    ../UI/Features/DashboardView.swift \
    ../UI/Features/ProfileSettingsView.swift \
    ../UI/Features/ProxyView.swift \
    ../UI/Features/ProfilesView.swift \
    ../UI/Features/RootView.swift \
    ../UI/Features/TargetAppViews.swift \
    ../UI/Models/DeviceCatalog.swift \
    ../UI/Models/GeneratedDeviceProfile.swift \
    ../UI/Models/DeviceProfile.swift \
    ../UI/Models/OperationState.swift \
    ../UI/Models/TargetApp.swift \
    ../UI/Models/ProxySettings.swift \
    ../UI/Models/ProfileGenerationSettings.swift \
    ../UI/Preview/PreviewData.swift \
    ../UI/Services/Device/DeviceService.swift \
    ../UI/Services/Device/DeviceErrors.swift \
    ../UI/Services/Device/OperationSupport.swift \
    ../UI/Services/Device/InstalledAppService.swift \
    ../UI/Services/Device/UnavailableService.swift \
    ../UI/Services/Profile/ProfileBackupTransaction.swift \
    ../UI/Services/Profile/ProfileChangeService.swift \
    ../UI/Services/Profile/ProfileGenerationService.swift \
    ../UI/Services/Profile/ProfileHistoryService.swift \
    ../UI/Services/Profile/ProfileRestoreService.swift \
    ../UI/Services/Profile/ProfileSettingsService.swift \
    ../UI/Services/TargetApp/PreferencesService.swift
H2PHONE_CFLAGS = -fobjc-arc
H2PHONE_SWIFTFLAGS = -D THEOS
H2PHONE_SWIFT_VERSION = 5
H2PHONE_SWIFT_BRIDGING_HEADER = Bridging-Header.h
H2PHONE_FRAMEWORKS = UIKit Foundation SwiftUI Combine
H2PHONE_RESOURCE_DIRS = Resources
ifeq ($(THEOS_PACKAGE_SCHEME),roothide)
H2PHONE_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/App/App.roothide.entitlements
else
H2PHONE_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/App/App.entitlements
endif

include $(THEOS_MAKE_PATH)/application.mk
