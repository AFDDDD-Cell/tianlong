// gg_stub.cpp
// Clean-room reimplementation of the gg.dll export surface used by
// GGService.exe (Mir2 GameGate). 32-bit, cdecl, ANSI strings.
//
// Build with Embarcadero bcc32c + ilink32 (see build.ps1).
// This stub does not reproduce the original packed license algorithm.
// It makes the gate start, returns a stable 8-byte session token, and
// supplies sane anti-speed detection intervals.

#include <windows.h>

#define STUB_API extern "C"

static const unsigned char kStubToken[8] = {'R','A','T','S','T','U','B','!'};
static const int kStubExpireSeconds = 315360000; // 10 years

// Tiger S-box table recovered from the original DLL (256 bytes, four 64-byte
// permutations; row 1 and row 3 are identical in the original key schedule).
static const unsigned char kTigerSBox[256] = {
    0x10, 0x3A, 0x2D, 0x02, 0x26, 0x3D, 0x28, 0x34, 0x33, 0x12, 0x1D, 0x00, 0x0E, 0x38, 0x05, 0x0F,
    0x0C, 0x25, 0x0D, 0x18, 0x2A, 0x17, 0x04, 0x2E, 0x29, 0x21, 0x36, 0x2B, 0x32, 0x13, 0x14, 0x2F,
    0x20, 0x16, 0x0A, 0x23, 0x37, 0x09, 0x19, 0x22, 0x15, 0x11, 0x3E, 0x39, 0x31, 0x01, 0x2C, 0x0B,
    0x03, 0x30, 0x07, 0x1E, 0x24, 0x1C, 0x1F, 0x27, 0x3C, 0x3B, 0x1B, 0x35, 0x06, 0x1A, 0x3F, 0x08,
    0x04, 0x29, 0x3C, 0x23, 0x03, 0x2A, 0x1A, 0x2C, 0x08, 0x3D, 0x15, 0x1C, 0x30, 0x09, 0x0F, 0x21,
    0x2E, 0x1F, 0x24, 0x0E, 0x19, 0x35, 0x18, 0x34, 0x25, 0x12, 0x14, 0x10, 0x0C, 0x07, 0x3E, 0x26,
    0x1B, 0x0A, 0x17, 0x11, 0x13, 0x01, 0x2D, 0x05, 0x22, 0x16, 0x2F, 0x0B, 0x31, 0x37, 0x36, 0x3F,
    0x20, 0x0D, 0x00, 0x33, 0x06, 0x2B, 0x3A, 0x3B, 0x38, 0x28, 0x1E, 0x32, 0x27, 0x39, 0x1D, 0x02,
    0x01, 0x30, 0x02, 0x0C, 0x2B, 0x16, 0x19, 0x03, 0x36, 0x34, 0x28, 0x1C, 0x08, 0x21, 0x0E, 0x39,
    0x1A, 0x2A, 0x1F, 0x12, 0x37, 0x1D, 0x24, 0x31, 0x22, 0x10, 0x25, 0x3D, 0x13, 0x3A, 0x0A, 0x1E,
    0x0F, 0x26, 0x15, 0x33, 0x09, 0x06, 0x05, 0x2F, 0x35, 0x1B, 0x3B, 0x2D, 0x00, 0x2E, 0x27, 0x17,
    0x38, 0x0B, 0x07, 0x18, 0x23, 0x0D, 0x04, 0x29, 0x14, 0x11, 0x32, 0x3F, 0x3C, 0x3E, 0x2C, 0x20,
    0x04, 0x29, 0x3C, 0x23, 0x03, 0x2A, 0x1A, 0x2C, 0x08, 0x3D, 0x15, 0x1C, 0x30, 0x09, 0x0F, 0x21,
    0x2E, 0x1F, 0x24, 0x0E, 0x19, 0x35, 0x18, 0x34, 0x25, 0x12, 0x14, 0x10, 0x0C, 0x07, 0x3E, 0x26,
    0x1B, 0x0A, 0x17, 0x11, 0x13, 0x01, 0x2D, 0x05, 0x22, 0x16, 0x2F, 0x0B, 0x31, 0x37, 0x36, 0x3F,
    0x20, 0x0D, 0x00, 0x33, 0x06, 0x2B, 0x3A, 0x3B, 0x38, 0x28, 0x1E, 0x32, 0x27, 0x39, 0x1D, 0x02
};

static const unsigned char kTigerPerm[24] = {
    0,1,6,7,8,9,10,11,12,13,14,15,2,3,4,5,18,19,20,21,22,23,16,17
};

static unsigned char kTigerInv[256];
static int kTigerInvReady = 0;

static void tiger_ensure_inv(void) {
    if (kTigerInvReady) return;
    for (int g = 0; g < 4; ++g)
        for (int x = 0; x < 64; ++x)
            kTigerInv[g * 64 + kTigerSBox[g * 64 + x]] = (unsigned char)x;
    kTigerInvReady = 1;
}

static void tiger_enc_block(const unsigned char* in, unsigned char* out) {
    unsigned b0 = in[0], b1 = in[1], b2 = in[2];
    unsigned g0 = (b0 & 3) | ((b1 & 0xF0) >> 2);
    unsigned g1 = (b0 >> 2) & 0x3F;
    unsigned g2 = (b1 & 0x0F) | ((b2 & 0xC0) >> 2);
    unsigned g3 = b2 & 0x3F;
    unsigned y = (unsigned)kTigerSBox[g0]
               | ((unsigned)kTigerSBox[64 + g1] << 6)
               | ((unsigned)kTigerSBox[128 + g2] << 12)
               | ((unsigned)kTigerSBox[192 + g3] << 18);
    unsigned c = 0;
    for (int j = 0; j < 24; ++j)
        if ((y >> kTigerPerm[j]) & 1) c |= 1u << j;
    out[0] = (unsigned char)(c & 0xFF);
    out[1] = (unsigned char)((c >> 8) & 0xFF);
    out[2] = (unsigned char)((c >> 16) & 0xFF);
}

static void tiger_dec_block(const unsigned char* in, unsigned char* out) {
    unsigned c = (unsigned)in[0] | ((unsigned)in[1] << 8) | ((unsigned)in[2] << 16);
    unsigned y = 0;
    for (int j = 0; j < 24; ++j)
        if ((c >> j) & 1) y |= 1u << kTigerPerm[j];
    unsigned g0 = y & 0x3F, g1 = (y >> 6) & 0x3F;
    unsigned g2 = (y >> 12) & 0x3F, g3 = (y >> 18) & 0x3F;
    unsigned i0 = kTigerInv[g0], i1 = kTigerInv[64 + g1];
    unsigned i2 = kTigerInv[128 + g2], i3 = kTigerInv[192 + g3];
    out[0] = (unsigned char)((i0 & 3) | (i1 << 2));
    out[1] = (unsigned char)((i2 & 0x0F) | ((i0 >> 2) << 4));
    out[2] = (unsigned char)((i3 & 0x3F) | (((i2 >> 4) & 3) << 6));
}

static const char kB64[] = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

static int b64_enc(const unsigned char* src, int n, char* dst, int cap) {
    int o = 0;
    for (int i = 0; i < n; i += 3) {
        unsigned v = (unsigned)src[i] << 16;
        if (i + 1 < n) v |= (unsigned)src[i + 1] << 8;
        if (i + 2 < n) v |= src[i + 2];
        if (o + 4 >= cap) return -1;
        dst[o++] = kB64[(v >> 18) & 0x3F];
        dst[o++] = kB64[(v >> 12) & 0x3F];
        dst[o++] = (i + 1 < n) ? kB64[(v >> 6) & 0x3F] : '=';
        dst[o++] = (i + 2 < n) ? kB64[v & 0x3F] : '=';
    }
    return o;
}

static int b64_chr(char c) {
    if (c >= 'A' && c <= 'Z') return c - 'A';
    if (c >= 'a' && c <= 'z') return c - 'a' + 26;
    if (c >= '0' && c <= '9') return c - '0' + 52;
    if (c == '+') return 62;
    if (c == '/') return 63;
    return -1;
}

static int b64_dec(const char* src, int n, unsigned char* dst, int cap) {
    int o = 0, acc = 0, bits = 0;
    for (int i = 0; i < n; ++i) {
        if (src[i] == '=') break;
        int v = b64_chr(src[i]);
        if (v < 0) continue;
        acc = (acc << 6) | v;
        bits += 6;
        if (bits >= 8) {
            bits -= 8;
            if (o >= cap) return -1;
            dst[o++] = (unsigned char)((acc >> bits) & 0xFF);
        }
    }
    return o;
}

static void stub_set_err(char* buf, int cap, const char* msg) {
    if (!buf || cap <= 0) return;
    if (!msg) msg = "";
    int i = 0;
    while (msg[i] && i < cap - 1) { buf[i] = msg[i]; ++i; }
    buf[i] = 0;
}

static int stub_copy_text(char* dst, int cap, const char* src) {
    if (!dst || cap <= 0) return 0;
    if (!src) src = "";
    int i = 0;
    while (src[i] && i < cap - 1) { dst[i] = src[i]; ++i; }
    dst[i] = 0;
    return i;
}

static void stub_fill_token(unsigned char* out, int len) {
    if (!out || len <= 0) return;
    int n = len < 8 ? len : 8;
    for (int i = 0; i < n; ++i) out[i] = kStubToken[i];
    for (int i = 8; i < len; ++i) out[i] = 0;
}

static int stub_ci_equal(const char* a, const char* b) {
    if (!a || !b) return 0;
    while (*a && *b) {
        char ca = *a;
        char cb = *b;
        if (ca >= 'A' && ca <= 'Z') ca = (char)(ca + ('a' - 'A'));
        if (cb >= 'A' && cb <= 'Z') cb = (char)(cb + ('a' - 'A'));
        if (ca != cb) return 0;
        ++a;
        ++b;
    }
    return *a == 0 && *b == 0;
}

STUB_API int __cdecl VG_Verify(const char* appDir, char* errBuf, int errBufLen,
                               unsigned char* tokenOut, int tokenOutLen) {
    (void)appDir;
    stub_set_err(errBuf, errBufLen, "");
    stub_fill_token(tokenOut, tokenOutLen);
    return 1;
}

STUB_API int __cdecl VG_VerifySecondary(const unsigned char* body, int bodyLen,
                                        char* errBuf, int errBufLen,
                                        unsigned char* tokenOut, int tokenOutLen,
                                        int* endTimeOut) {
    (void)body;
    (void)bodyLen;
    stub_set_err(errBuf, errBufLen, "");
    stub_fill_token(tokenOut, tokenOutLen);
    if (endTimeOut) *endTimeOut = kStubExpireSeconds;
    return 1;
}

STUB_API int __cdecl VG_BuildRequestCode(const char* appDir, int gatePort,
                                         char* outBuf, int outCap,
                                         char* ipOut, int ipOutLen,
                                         char* errBuf, int errBufLen) {
    (void)appDir;
    (void)gatePort;
    stub_copy_text(outBuf, outCap, "RAT-STUB-00000000-0000-0000-0000-000000000000");
    stub_copy_text(ipOut, ipOutLen, "127.0.0.1");
    stub_set_err(errBuf, errBufLen, "");
    return 1;
}

STUB_API int __cdecl VG_TigerDecode(const unsigned char* token, const char* tigerData,
                                    unsigned int keyOffset, unsigned char* outBuf, int cap) {
    (void)token;
    (void)keyOffset;
    if (!tigerData || !outBuf || cap <= 0) return 0;
    int slen = 0;
    while (tigerData[slen]) ++slen;
    int bar = slen;
    for (int i = 0; i < slen; ++i) if (tigerData[i] == '|') { bar = i; break; }
    unsigned char* tmp = (unsigned char*)LocalAlloc(LMEM_FIXED, (unsigned)(bar + 3));
    if (!tmp) return -1;
    int n = b64_dec(tigerData, bar, tmp, bar + 3);
    if (n <= 0) { LocalFree(tmp); return 0; }
    tiger_ensure_inv();
    int m = ((n + 2) / 3) * 3;
    int produced = 0;
    for (int i = 0; i < m; i += 3) {
        unsigned char blk[3] = {0, 0, 0};
        for (int k = 0; k < 3 && i + k < n; ++k) blk[k] = tmp[i + k];
        unsigned char out[3];
        tiger_dec_block(blk, out);
        for (int k = 0; k < 3 && i + k < n; ++k) {
            if (produced >= cap - 1) { LocalFree(tmp); return produced; }
            outBuf[produced++] = out[k];
        }
    }
    outBuf[produced] = 0;
    LocalFree(tmp);
    return produced;
}

STUB_API int __cdecl VG_TigerEncode(const unsigned char* token, const unsigned char* data,
                                    int len, unsigned int keyOffset, char* outBuf, int cap) {
    (void)token;
    (void)keyOffset;
    if (!data || !outBuf || cap <= 0) return 0;
    if (len < 0) len = 0;
    int m = ((len + 2) / 3) * 3;
    if (m > 0) {
        unsigned char* tmp = (unsigned char*)LocalAlloc(LMEM_FIXED, (unsigned)m);
        if (!tmp) return -1;
        for (int i = 0; i < m; i += 3) {
            unsigned char blk[3] = {0, 0, 0};
            for (int k = 0; k < 3 && i + k < len; ++k) blk[k] = data[i + k];
            unsigned char out[3];
            tiger_enc_block(blk, out);
            for (int k = 0; k < 3 && i + k < len; ++k) tmp[i + k] = out[k];
        }
        int n = b64_enc(tmp, len, outBuf, cap);
        LocalFree(tmp);
        if (n < 0) return -1;
        if (n + 3 >= cap) return -1;
        outBuf[n++] = '|'; outBuf[n++] = 'L'; outBuf[n++] = 'H';
        outBuf[n] = 0;
        return n;
    }
    if (cap < 4) return -1;
    outBuf[0] = '|'; outBuf[1] = 'L'; outBuf[2] = 'H'; outBuf[3] = 0;
    return 3;
}

STUB_API int __cdecl VG_TigerFindLHSuffix(const unsigned char* token, const unsigned char* data,
                                          int offset, int len) {
    (void)token;
    (void)data;
    (void)offset;
    (void)len;
    return -1;
}

STUB_API double __cdecl VG_EffectiveAtk(const unsigned char* token, double ui) {
    (void)token;
    return ui;
}

STUB_API double __cdecl VG_EffectiveWalk(const unsigned char* token, double ui) {
    (void)token;
    return ui;
}

STUB_API int __cdecl VG_AbilityField(const unsigned char* token, const char* key,
                                     int* outOffset, int* outFmt) {
    (void)token;
    (void)key;
    if (outOffset) *outOffset = 0;
    if (outFmt) *outFmt = 0;
    return 0;
}

STUB_API int __cdecl VG_DetectInterval(const unsigned char* token, int attackMs, int castMs,
                                       double cureInterval, double shopTime,
                                       double tradeInterval, double chatInterval,
                                       double skillInterval, double detectFactor,
                                       const char* bucket, int detectRatioPercent) {
    (void)token;
    double base = 0.0;
    if (stub_ci_equal(bucket, "attack")) base = (double)attackMs;
    else if (stub_ci_equal(bucket, "cast")) base = (double)castMs;
    else if (stub_ci_equal(bucket, "cure")) base = cureInterval;
    else if (stub_ci_equal(bucket, "shop") || stub_ci_equal(bucket, "buy")) base = shopTime;
    else if (stub_ci_equal(bucket, "trade")) base = tradeInterval;
    else if (stub_ci_equal(bucket, "chat")) base = chatInterval;
    else if (stub_ci_equal(bucket, "skill")) base = skillInterval;
    else return 0; // walk / unknown buckets are handled by managed code

    if (base <= 0.0) return 0;

    double ratio = (double)detectRatioPercent;
    if (ratio < 1.0) ratio = 1.0;
    if (ratio > 100.0) ratio = 100.0;

    double factor = detectFactor;
    if (!(factor > 0.0)) factor = 1.0;
    if (factor > 10.0) factor = 10.0;

    double scaled = base * factor * ratio / 100.0;
    if (scaled < 20.0) scaled = 20.0;
    if (scaled > 60000.0) scaled = 60000.0;
    return (int)(scaled + 0.5);
}
