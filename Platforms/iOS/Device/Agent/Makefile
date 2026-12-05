include $(THEOS)/makefiles/common.mk

TOOL_NAME = H2Agent
H2Agent_FILES = main.m H2AgentCredentials.m H2AgentRouter.m \
    ../ScreenHelper/H2ScreenCapture.m \
    ../App/H2ConfigManager.m \
    ../App/H2Logger.m \
    ../App/H2ProxyConfigService.m \
    ../App/H2SystemWiFiProxyClient.m
H2Agent_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/App -I$(THEOS_PROJECT_DIR)/ScreenHelper
H2Agent_FRAMEWORKS = Foundation Security UIKit CoreGraphics CoreMedia CoreVideo IOSurface QuartzCore VideoToolbox
H2Agent_LDFLAGS = -Wl,-dead_strip_dylibs
H2Agent_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/Agent/Agent.entitlements
H2Agent_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
