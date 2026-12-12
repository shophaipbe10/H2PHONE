ARCHS = arm64

include $(THEOS)/makefiles/common.mk

TOOL_NAME = H2TunnelDaemon
H2TunnelDaemon_FILES = main.m
H2TunnelDaemon_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/App -I$(THEOS_PROJECT_DIR)/Vendor/Tun2Proxy/include
H2TunnelDaemon_FRAMEWORKS = Foundation Security SystemConfiguration
H2TunnelDaemon_LDFLAGS = -Wl,-force_load,$(THEOS_PROJECT_DIR)/Vendor/Tun2Proxy/lib/libtun2proxy.a -lc++ -lz -framework Security -framework SystemConfiguration
H2TunnelDaemon_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/TunnelDaemon/TunnelDaemon.entitlements
H2TunnelDaemon_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
