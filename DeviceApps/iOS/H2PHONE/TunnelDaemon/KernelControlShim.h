#ifndef H2_KERNEL_CONTROL_SHIM_H
#define H2_KERNEL_CONTROL_SHIM_H

#include <stdint.h>
#include <sys/ioccom.h>
#include <sys/socket.h>

#ifndef AF_SYSTEM
#define AF_SYSTEM 32
#endif
#ifndef PF_SYSTEM
#define PF_SYSTEM AF_SYSTEM
#endif
#ifndef AF_SYS_CONTROL
#define AF_SYS_CONTROL 2
#endif
#ifndef SYSPROTO_CONTROL
#define SYSPROTO_CONTROL 2
#endif

#define H2_MAX_KCTL_NAME 96

struct h2_ctl_info {
    uint32_t ctl_id;
    char ctl_name[H2_MAX_KCTL_NAME];
};

struct h2_sockaddr_ctl {
    uint8_t sc_len;
    uint8_t sc_family;
    uint16_t ss_sysaddr;
    uint32_t sc_id;
    uint32_t sc_unit;
    uint32_t sc_reserved[5];
};

#ifndef CTLIOCGINFO
#define CTLIOCGINFO _IOWR('N', 3, struct h2_ctl_info)
#endif

#define H2_UTUN_OPT_IFNAME 2

#endif
