#include "check.h"
#include "channel/shared_writer.h"
#include "pools/joaat.h"
#include "pools/pool_view.h"
#include "settings/profile.h"
#include "telemetry/row_builder.h"
#include <windows.h>
#include <cstring>
#include <fstream>
#include <sstream>

namespace {
using namespace ur;

struct FakePool {
    std::uint64_t items = 1, flags = 1;
    std::uint32_t capacity, itemSize;
    std::int32_t first = 0, last = 0;
    std::uint32_t used;
    std::uint32_t pad = 0;
};

struct NullLog : ILog {
    void write(const std::string&) override {}
};

void patterns() {
    std::uint8_t data[] = {0x11, 0xAA, 0x01, 0xBB, 0xAA, 0x02, 0xBB, 0xCC, 0xCC, 0xCC};
    std::vector<Region> code = {{data, sizeof data}};
    CHECK(Pattern("AA ? BB").findAll(code).size() == 2);
    CHECK(Pattern("CC CC").findAll(code).size() == 2);   // solapadas
    CHECK(findUnique(code, "AA 02 BB") == data + 4);
    CHECK(findUnique(code, "AA ? BB") == nullptr);
    CHECK(findUnique(code, "DD") == nullptr);
    CHECK(findUnique(code, "? 02") == data + 4);
    CHECK(!Pattern("? ?").valid());
    CHECK(findUnique(code, "BB CC CC CC CC") == nullptr);   // no lee más allá del final
}

void ini(const std::string& path) {
    IniReader reader("\xEF\xBB\xBF[General]\nPerfil = alto ; comentario\n[Perfil.alto]\nObject=3300\nDummy Object=15000\n"
                     "fwscriptguid=8000\nMal=abc\n[Memoria.alto]\nHeapMiB=9999\n");
    Profile p = loadProfile(reader);
    CHECK(p.name == "alto");
    CHECK(p.heapMiB == MaxHeapMiB);
    CHECK(p.pools.size() == 2);
    CHECK(p.ignored.size() == 2);
    CHECK(loadProfile(IniReader("")).name == "diagnostico");
    CHECK(!loadProfile(IniReader("[Perfil.diagnostico]\nObject=9000\n[Memoria.diagnostico]\nHeapMiB=1024")).changesAnything());

    std::ifstream file(path, std::ios::binary);
    CHECK(file.good());
    std::stringstream text;
    text << file.rdbuf();
    Profile shipped = loadProfile(IniReader(text.str()));
    CHECK(shipped.name == "diagnostico" && !shipped.changesAnything() && !shipped.census);
    std::string high = text.str();
    high.replace(high.find("Perfil=diagnostico"), 18, "Perfil=alto");
    Profile alto = loadProfile(IniReader(high));
    CHECK(alto.pools.size() == 10 && alto.ignored.empty() && alto.heapMiB == 1024 && alto.streamMiB == 1536);
}

void sizes() {
    CHECK(joaat("fwscriptguid") == 0x7311A8D7u);   // constante citada por ScriptHookVDotNet
    CHECK(joaat("Object") == joaat("object"));
    SizeTable table;
    table.configure({{joaat("Object"), 3300}, {joaat("Peds"), 100}, {joaat("fwscriptguid"), 9000}});
    CHECK(table.decide(joaat("Object"), 2300) == 3300);
    CHECK(table.decide(joaat("Peds"), 450) == 450);        // nunca baja
    CHECK(table.decide(joaat("fwscriptguid"), 3072) == 3072);
    CHECK(table.decide(joaat("Vehicles"), 300) == 300);
    CHECK(table.decide(joaat("Object"), 0) == 0);
    SizeRequest request;
    CHECK(table.find(joaat("Peds"), request) && request.original == 450 && request.requested == 450);
    CHECK(!table.find(joaat("nadie"), request));
    CHECK(table.requestsSeen() == 4);
}

void pools() {
    ProcessMemory memory;
    FakePool pool{};
    pool.capacity = 256;
    pool.itemSize = 64;
    pool.used = 0xC0000000u | 250;
    auto state = readBasePool(memory, &pool);
    CHECK(state && state->capacity == 256 && state->used == 250 && state->itemSize == 64);
    pool.used = 300;
    CHECK(!readBasePool(memory, &pool));
    CHECK(!readBasePool(memory, nullptr));
    CHECK(!readBasePool(memory, reinterpret_cast<void*>(0x10)));

    static AllocateWatch watch;
    pool.used = 250;
    watch.note(&pool, 250, false);
    watch.note(&pool, 256, true);
    watch.note(&pool, 10, false);
    GlobalPools globals;
    SizeTable table;
    table.decide(joaat("CTask"), 8192);
    RowBuilder builder(memory, globals, table, watch, {"CTask"});
    auto rows = builder.build();
    CHECK(rows.size() == 2);
    CHECK(rows.size() == 2 && rows[0].capRequested == 8192 && rows[0].capReal == 0);
    CHECK(rows.size() == 2 && std::strcmp(rows[1].name, "cap256_item64") == 0 && rows[1].peak == 256 && rows[1].failures == 1);
}

void sharedChannel() {
    wchar_t folder[MAX_PATH];
    GetTempPathW(MAX_PATH, folder);
    std::wstring path = std::wstring(folder) + L"limites_prueba.bin";
    SharedWriter writer;
    CHECK(writer.open(path, L"Local\\UltimoRefugioLimitsPrueba"));
    channel::Header header{};
    header.state = channel::Observing;
    header.heapOriginalMiB = 478;
    channel::Row row{};
    row.capReal = 3300;
    writer.publish(header, {row});
    HANDLE mapping = OpenFileMappingW(FILE_MAP_READ, FALSE, L"Local\\UltimoRefugioLimitsPrueba");
    auto view = static_cast<const std::uint8_t*>(MapViewOfFile(mapping, FILE_MAP_READ, 0, 0, channel::Size));
    CHECK(view != nullptr);
    if (!view) return;
    auto u32 = [&](std::size_t at) { std::uint32_t v; std::memcpy(&v, view + at, 4); return v; };
    CHECK(u32(0) == channel::Magic && u32(4) == 1 && u32(8) == 16384 && u32(12) % 2 == 0);
    CHECK(u32(16) == 3 && u32(20) == 1 && u32(48) == 478 && u32(256 + 56) == 3300);
}
}

namespace test {
void unitTests(const std::string& iniPath) {
    patterns();
    ini(iniPath);
    sizes();
    pools();
    sharedChannel();
}
}
