#include "telemetry/sampler.h"
#include <cstdio>
#include <cstring>

namespace ur {
void Status::set(channel::State state, const std::string& reason) {
    std::lock_guard<std::mutex> lock(gate_);
    header_.state = state;
    std::memset(header_.reason, 0, sizeof header_.reason);
    std::snprintf(header_.reason, sizeof header_.reason, "%s", reason.c_str());
}
void Status::setHeap(std::uint32_t original, std::uint32_t applied) {
    std::lock_guard<std::mutex> lock(gate_);
    header_.heapOriginalMiB = original;
    header_.heapAppliedMiB = applied;
}
void Status::setStream(std::uint32_t original, std::uint32_t applied) {
    std::lock_guard<std::mutex> lock(gate_);
    header_.streamOriginalMiB = original;
    header_.streamAppliedMiB = applied;
}
channel::Header Status::header() const {
    std::lock_guard<std::mutex> lock(gate_);
    return header_;
}

Sampler::Sampler(Status& status, RowBuilder& rows, SharedWriter& writer, ILog& log)
    : status_(status), rows_(rows), writer_(writer), log_(log) {}

void Sampler::sample() {
    channel::Header header = status_.header();
    header.privateBytes = privateBytes();
    // DXGI se deja para más tarde: al principio el juego aún está creando su dispositivo.
    if (++ticks_ > 15) video_.query(header.vramUsed, header.vramBudget);
    // Hasta que el arranque termina, la lista de pools se está rellenando en el hilo del juego.
    std::vector<channel::Row> rows;
    if (header.state != channel::Starting) rows = rows_.build();
    writer_.publish(header, rows);
    if (!tableLogged_ && ticks_ >= 120) {
        tableLogged_ = true;
        for (const channel::Row& r : rows)
            log_.line("pool %s: original=%u pedida=%u real=%u usados=%u pico=%u fallos=%u", r.name, r.capOriginal,
                      r.capRequested, r.capReal, r.used, r.peak, r.failures);
    }
}
}
