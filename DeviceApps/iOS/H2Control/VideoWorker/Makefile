include $(THEOS)/makefiles/common.mk

TOOL_NAME = H2VideoWorker
H2VideoWorker_FILES = main.m H2VideoEncoder.m
H2VideoWorker_CFLAGS = -fobjc-arc
H2VideoWorker_FRAMEWORKS = Foundation UIKit CoreGraphics CoreMedia CoreVideo VideoToolbox
H2VideoWorker_CODESIGN_FLAGS = -S$(THEOS_PROJECT_DIR)/Daemon/H2ControlDaemon.entitlements
H2VideoWorker_INSTALL_PATH = /usr/libexec

include $(THEOS_MAKE_PATH)/tool.mk
