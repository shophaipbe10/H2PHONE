include $(THEOS)/makefiles/common.mk

TOOL_NAME = Agent
Agent_FILES = main.m AgentCredentials.m AgentRouter.m \
    ../App/ConfigManager.m \
    ../App/Logger.m \
    ../App/ProxyConfigService.m \
    ../App/SystemWiFiProxyClient.m
Agent_CFLAGS = -fobjc-arc -I$(THEOS_PROJECT_DIR)/App
Agent_FRAMEWORKS = Foundation Security
Agent_LDFLAGS = -Wl,-dead_strip_dylibs
Agent_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/Agent/Agent.entitlements
Agent_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
