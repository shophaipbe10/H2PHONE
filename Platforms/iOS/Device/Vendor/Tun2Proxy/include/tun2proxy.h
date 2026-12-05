#ifndef H2_TUN2PROXY_H
#define H2_TUN2PROXY_H
#include <stdbool.h>
#include <stdint.h>
#ifdef __cplusplus
extern "C" {
#endif
int32_t tun2proxy_run_with_cli_args(const char *cli_args, uint16_t tun_mtu, bool packet_information);
int32_t tun2proxy_stop(void);
#ifdef __cplusplus
}
#endif
#endif
