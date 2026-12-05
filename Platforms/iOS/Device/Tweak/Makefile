include $(THEOS)/makefiles/common.mk

TWEAK_NAME = Hook
Hook_FILES = Tweak.xm WebFingerprint.m KeychainProfile.m ProxyHook.m ../App/H2ConfigManager.m
Hook_CFLAGS = -fobjc-arc -Wno-deprecated-declarations -I$(THEOS_PROJECT_DIR)/App
Hook_FRAMEWORKS = UIKit Foundation WebKit AdSupport CoreLocation CoreTelephony CoreMotion SystemConfiguration Security CFNetwork

include $(THEOS_MAKE_PATH)/tweak.mk
