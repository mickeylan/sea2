// Offline only: render already-audited register requests with YMFM's YM3812.
// YMFM copyright Aaron Giles, BSD-3-Clause: third_party/ymfm/LICENSE.
// No DOS/BIOS execution, port I/O, MIDI, instrument substitution or runtime plugin.
#include "third_party/ymfm/ymfm_opl.h"
#include <cstdint>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include <vector>

static uint32_t read_le(std::istream &in, unsigned bytes)
{
    uint32_t value = 0;
    for (unsigned i = 0; i < bytes; ++i) {
        int c = in.get();
        if (c == std::char_traits<char>::eof()) throw std::runtime_error("truncated input");
        value |= uint32_t(uint8_t(c)) << (8 * i);
    }
    return value;
}

struct Event { uint32_t sample; uint8_t reg, value; };

int main(int argc, char **argv)
{
    try {
        if (argc != 3) throw std::runtime_error("usage: Sea2OplRender input.seq output.pcm");
        std::ifstream in(argv[1], std::ios::binary);
        if (!in) throw std::runtime_error("cannot open input");
        char magic[8];
        in.read(magic, 8);
        if (!in || std::string(magic, 8) != std::string("SEA2OPL1", 8))
            throw std::runtime_error("bad sequence magic");
        uint32_t frames = read_le(in, 4), count = read_le(in, 4);
        // Full conditional scene lifetime plus bounded chip release exceeds8M.
        // Keep a hard offline bound (~201s), not an unbounded song-length bypass.
        if (!frames || frames > 10000000 || count > 100000)
            throw std::runtime_error("bounded frame/event count required");
        std::vector<Event> events;
        uint32_t previous = 0;
        for (uint32_t i = 0; i < count; ++i) {
            uint32_t sample = read_le(in, 4), reg = read_le(in, 2);
            uint8_t value = uint8_t(read_le(in, 1));
            uint32_t reserved = read_le(in, 1);
            if (sample >= frames || (i && sample < previous) || reg > 255 || reserved)
                throw std::runtime_error("invalid event/order/register/reserved byte");
            if (reg >= 2 && reg <= 4)
                throw std::runtime_error("timer/status probing is not an offline score event");
            events.push_back({sample, uint8_t(reg), value});
            previous = sample;
        }
        if (in.get() != std::char_traits<char>::eof()) throw std::runtime_error("trailing input");
        // Default interface callbacks suffice here: no hardware timers, busy waits,
        // external memory, IRQ/status reads or asynchronous runtime control.
        ymfm::ymfm_interface intf;
        ymfm::ym3812 chip(intf);
        chip.reset();
        std::ofstream out(argv[2], std::ios::binary | std::ios::trunc);
        if (!out) throw std::runtime_error("cannot create PCM output");
        size_t event = 0;
        int32_t minimum = 32767, maximum = -32768;
        uint64_t nonzero = 0;
        for (uint32_t frame = 0; frame < frames; ++frame) {
            while (event < events.size() && events[event].sample == frame) {
                chip.write_address(events[event].reg);
                chip.write_data(events[event].value);
                ++event;
            }
            ymfm::ym3812::output_data sample;
            chip.generate(&sample);
            int32_t value = sample.data[0];
            if (value < -32768 || value > 32767)
                throw std::runtime_error("YM3812 output outside signed16; refuse silent clipping");
            minimum = std::min(minimum, value);
            maximum = std::max(maximum, value);
            nonzero += value != 0;
            uint16_t bits = uint16_t(int16_t(value));
            out.put(char(bits & 255));
            out.put(char(bits >> 8));
        }
        out.close();
        if (!out || event != events.size()) throw std::runtime_error("output write/unconsumed event");
        std::cout << "PASS YM3812 PCM frames=" << frames << " events=" << event
                  << " nonzero=" << nonzero << " min=" << minimum << " max=" << maximum << '\n';
        return 0;
    } catch (const std::exception &e) {
        std::cerr << "FAIL OPL render: " << e.what() << '\n';
        return 1;
    }
}
