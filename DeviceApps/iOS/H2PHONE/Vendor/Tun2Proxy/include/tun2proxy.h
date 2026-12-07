#ifndef H2_TUN2PROXY_H
#define H2_TUN2PROXY_H
#include <stdbool.h>
#include <stdint.h>
int32_t tun2proxy_run_with_cli_args(const char *args, uint16_t mtu, bool packet_information);
int32_t tun2proxy_stop(void);
#endif
