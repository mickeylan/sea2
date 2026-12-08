// Runtime YM3812 bridge, explicitly authorized for Sea2 Windows preview.
// YMFM Aaron Giles BSD-3-Clause; see third_party/ymfm/LICENSE.
#include "third_party/ymfm/ymfm_opl.h"
#include <new>
#include <cstdint>
struct Sea2Chip {
    ymfm::ymfm_interface interface;
    ymfm::ym3812 chip;
    Sea2Chip():chip(interface){chip.reset();}
};
#define API extern "C" __declspec(dllexport)
API void* sea2_opl_create(){try{return new Sea2Chip();}catch(...){return nullptr;}}
API void sea2_opl_delete(void* p){delete static_cast<Sea2Chip*>(p);}
API int sea2_opl_write(void* p,int reg,int value){
    if(!p||reg<0||reg>255||value<0||value>255||(reg>=2&&reg<=4))return 0;
    auto& c=static_cast<Sea2Chip*>(p)->chip;c.write_address(uint8_t(reg));c.write_data(uint8_t(value));return 1;
}
API int sea2_opl_sample(void* p){
    if(!p)return 0;
    ymfm::ym3812::output_data out;static_cast<Sea2Chip*>(p)->chip.generate(&out);
    return out.data[0]; // no gain, clipping, normalization, timer or hardware access
}
