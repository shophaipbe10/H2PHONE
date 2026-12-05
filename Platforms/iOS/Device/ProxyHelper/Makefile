include $(THEOS)/makefiles/common.mk

TOOL_NAME = H2ProxyHelper
H2ProxyHelper_FILES = main.m
H2ProxyHelper_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/App
H2ProxyHelper_FRAMEWORKS = Foundation SystemConfiguration Security
H2ProxyHelper_LDFLAGS = -Wl,-dead_strip_dylibs
H2ProxyHelper_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/ProxyHelper/ProxyHelper.entitlements
H2ProxyHelper_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
