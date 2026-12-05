include $(THEOS)/makefiles/common.mk

TOOL_NAME = ProxyHelper
ProxyHelper_FILES = main.m
ProxyHelper_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/App
ProxyHelper_FRAMEWORKS = Foundation SystemConfiguration Security
ProxyHelper_LDFLAGS = -Wl,-dead_strip_dylibs
ProxyHelper_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/ProxyHelper/ProxyHelper.entitlements
ProxyHelper_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
