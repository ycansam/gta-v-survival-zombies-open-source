#pragma once
#include "channel/shared_writer.h"
#include "logging/log.h"
#include "telemetry/process_usage.h"
#include "telemetry/row_builder.h"
#include <mutex>

namespace ur {
// Estado que fija el arranque y que cada muestra copia al canal.
class Status {
public:
    void set(channel::State state, const std::string& reason);
    void setHeap(std::uint32_t original, std::uint32_t applied);
    void setStream(std::uint32_t original, std::uint32_t applied);
    channel::Header header() const;
private:
    mutable std::mutex gate_;
    channel::Header header_{};
};

class Sampler {
public:
    Sampler(Status& status, RowBuilder& rows, SharedWriter& writer, ILog& log);
    void sample();
private:
    Status& status_;
    RowBuilder& rows_;
    SharedWriter& writer_;
    ILog& log_;
    VideoMemory video_;
    unsigned ticks_ = 0;
    bool tableLogged_ = false;
};
}
