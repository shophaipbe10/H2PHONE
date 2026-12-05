TARGET := iphone:clang:latest:16.0
ARCHS := arm64

include $(THEOS)/makefiles/common.mk

BUNDLE_NAME = H2TunnelProvider
H2TunnelProvider_BUNDLE_EXTENSION = appex
H2TunnelProvider_FILES = H2PacketTunnelProvider.m
H2TunnelProvider_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/Vendor/Tun2Proxy/include
H2TunnelProvider_LDFLAGS = $(THEOS_PROJECT_DIR)/Vendor/Tun2Proxy/lib/libtun2proxy.a -lc++ -lz -framework Security -framework SystemConfiguration
H2TunnelProvider_FRAMEWORKS = Foundation NetworkExtension
H2TunnelProvider_RESOURCE_DIRS = Resources
H2TunnelProvider_INSTALL_PATH = /Applications/H2PHONE.app/PlugIns
H2TunnelProvider_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/TunnelProvider/TunnelProvider.entitlements

include $(THEOS_MAKE_PATH)/bundle.mk
