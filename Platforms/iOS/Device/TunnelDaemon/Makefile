include $(THEOS)/makefiles/common.mk

TOOL_NAME = H2TunnelDaemon
H2TunnelDaemon_FILES = main.m
H2TunnelDaemon_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/App
H2TunnelDaemon_FRAMEWORKS = Foundation Security
H2TunnelDaemon_LDFLAGS = -Wl,-dead_strip_dylibs
H2TunnelDaemon_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/TunnelDaemon/TunnelDaemon.entitlements
H2TunnelDaemon_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
