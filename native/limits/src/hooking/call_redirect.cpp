#include "hooking/call_redirect.h"
#include "hooking/patch.h"

namespace ur {
std::size_t redirectCalls(const std::vector<std::uint8_t*>& calls, const std::uint8_t* stub) {
    std::size_t done = 0;
    for (std::uint8_t* call : calls) {
        std::int64_t offset = stub - (call + 5);
        if (offset > INT32_MAX || offset < INT32_MIN) continue;
        std::int32_t rel = static_cast<std::int32_t>(offset);
        if (writeBytes(call + 1, &rel, sizeof rel)) ++done;
    }
    return done;
}
}
