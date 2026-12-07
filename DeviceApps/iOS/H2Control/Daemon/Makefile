include $(THEOS)/makefiles/common.mk

TOOL_NAME = H2ControlDaemon
H2ControlDaemon_FILES = main.m H2ControlServer.m H2ScreenBackend.m H2VideoStream.m H2WebRTCService.m
H2ControlDaemon_CFLAGS = -fobjc-arc
H2ControlDaemon_FRAMEWORKS = Foundation UIKit QuartzCore CoreVideo WebRTC
H2ControlDaemon_CFLAGS += -F$(THEOS_PROJECT_DIR)/Vendor/WebRTC
H2ControlDaemon_LDFLAGS = -F$(THEOS_PROJECT_DIR)/Vendor/WebRTC -Wl,-rpath,@loader_path/Frameworks -Wl,-dead_strip_dylibs
H2ControlDaemon_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/Daemon/H2ControlDaemon.entitlements
H2ControlDaemon_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
