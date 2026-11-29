"""Authenticate secondarysixchannel/glide snapshots towardWAV; NOT actualsong/audio.

Reads fixedoriginals only via boundedembeddedaudit. WritesBuildsJSON only.
No originalCOMEXE/BIOS/saves/researchwrites/install/playerchanges.
"""
import argparse
from dataclasses import asdict, replace
import hashlib
import importlib.util
import json
from pathlib import Path
import random
import struct

import OpeningMusicSecondary as model
from OpeningMusicWave import WaveState

_spec = importlib.util.spec_from_file_location("mappingaudit", Path(__file__).with_name("Trace-OpeningMusicModulation.py"))
prior = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(prior)
embedded = prior.embedded
require = embedded.require
BODIES = (
    (0x103d, 0x10a5, "ec0299cc75894aeb3f2243a1fe3e61ca7ab281abcfc1834f60dcc7d39a299db8"),
    (0x11a6, 0x1251, "b7737afc5dedba2f8e10d712072f45ab950e70ba755b34d303f7ca29ec431c9f"),
    (0xa4d, 0xa96, "303efb92a3a4c538a485208ade295a7541111f193e628819fda44a0019d6fea9"),
    (0xa96, 0xaab, "20a91822fa7eb8243dfc0897b033e8d17b734ceef8ae6a939e9a124c63b197b9"),
    (0xf66, 0xf7f, "064bf4be129bbd18c1698e0355ab7ef30109b275e9b83159de93bdb3ad742b8a"),
    (0xfac, 0xfc1, "1f2d83c4cefe4dc377bf789b873896568fbab48bdbb05006349cfd55608c11ff"),
    (0x7ca, 0x7fb, "ac9bcf38cc84150d40a5540283dc455d46bfd16988e04d268026f16f23d2061c"),
)
CALLS = ((0x1225, 0x1110), (0x122a, 0xfac), (0x1235, 0x103d), (0x10a1, 0x7ca),
         (0xfb3, 0xf66), (0xa92, 0xabf))
ANCHORS = (
    (0x120c, "bf8c04b9060051f6451b4075118b75168b45188ec00bc67421e8e8feeb1ce87ffdf6451b047402f7d8e805fe817d24ff7f750789451080651bbf5983c72ee2c6ff06ce05c3"),
    (0xa96, "f6451b80750e804d0408f64504047404804d1b83c3"),
    (0x7f8, "5b58c3"),
)
GLIDE_SHA = "f947e4f2938618f36a2bf1e82fc50b96ab9f499b1f070657101c37327ad9246c"
CONTROL_SHA = "ca1e2cfa49c13c62484d7aa199112343811fd16c77e16fefad4ef55d5c490c4c"


def validate(driver):
    for a, b, digest in BODIES:
        require(embedded.sha(driver[a - 256:b - 256]) == digest, "secondarybody%x" % a)
    for a, target in CALLS:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == target,
                "secondarycall%x" % a)
    for a, encoded in ANCHORS:
        require(driver[a - 256:a - 256 + len(encoded) // 2].hex() == encoded, "secondaryanchor%x" % a)
    require(embedded.sha(driver[0x4e6:0x500]) == GLIDE_SHA and struct.unpack_from("<13H", driver, 0x4e6) == model.GLIDE_DEPTHS,
            "original13glidedepths")
    require(embedded.sha(driver[0xa44:0xa6e]) == CONTROL_SHA and
            struct.unpack_from("<21H", driver, 0xa44) == embedded.model.HANDLERS, "secondarycontroltable21")
    require(embedded.model.HANDLERS[0xf7 - 0xeb] == 0xa4d and embedded.model.HANDLERS[0xf8 - 0xeb] == 0xa96,
            "F7setupversusF8enable")


def reference_glide(state, channel):
    """SeparateunsignedscalarFAC+sourceformula reference; preservesraw8000andAX."""
    phase = state.wave.phase
    if phase != 32767:
        result = (phase + state.wave.speed * state.wave.direction) % 65536
        if (phase < 32768) != (result < 32768):
            phase = 32767
        else:
            phase = result
    factor = (65536 - phase) % 65536 if state.aux % 8 >= 4 else phase
    #depth127 makes1030formula's firststage identity including-32768, no helperreuse.
    requested = prior.reference_pitch(factor, 127, state.depth, state.base_pitch)
    cache = state.pitch_cache
    writes = ()
    if requested != cache & 0xdfff:
        cache = requested | (cache & 8192)
        writes = ((160 + channel, requested % 256), (176 + channel, cache // 256))
    return phase, (state.aux & 191 if phase == 32767 else state.aux), (requested if phase == 32767 else state.base_pitch), cache, writes


def audit(root, output):
    prior.audit(root, output)
    driver = (root / "FMDRV.COM").read_bytes()
    opening = (root / "OPEN.EXE").read_bytes()
    require(embedded.sha(driver) == embedded.DRIVER_SHA and embedded.sha(opening) == embedded.OPEN_SHA, "freshsecondarysourceidentity")
    require(driver == Path("Logs/ui-static/opening-timer-driver.bin").read_bytes(), "staticdisassemblycopysourceidentity")
    validate(driver)
    for a in [a for a, _, _ in BODIES] + [0x5e6, 0xb44]:
        changed = bytearray(driver)
        changed[a - 256] ^= 1
        try:
            validate(changed)
        except ValueError:
            pass
        else:
            raise ValueError("secondarysourcemutationaccepted")
    rng = random.Random(0x120c)
    matching, faults = 0, 0
    for _ in range(20000):
        index = rng.randrange(6)
        state = model.SecondaryChannel(aux=64 | (4 if rng.randrange(2) else 0),
                                       wave=WaveState(rng.randrange(65536), direction=rng.randrange(65536),
                                                      phase=rng.randrange(65536), tick=rng.randrange(65536), random_seed=901),
                                       depth=rng.randrange(65536), base_pitch=rng.randrange(8192), pitch_cache=rng.randrange(65536))
        try:
            expected = reference_glide(state, index)
        except OverflowError:
            try:
                model.glide_step(state, index, 893)
            except OverflowError:
                faults += 1
            else:
                raise ValueError("glideDIVfaultlost")
        else:
            result, writes = model.glide_step(state, index, 893)
            require((result.wave.phase, result.aux, result.base_pitch, result.pitch_cache, writes) == expected, "independentglidescalarmatch")
            require(result.wave.tick == state.wave.tick and result.wave.random_seed == 901 and
                    result.counters == state.counters and result.level_cache == state.level_cache, "glidenotickvolumeorseedmutation")
            matching += 1
    source = json.loads((output / "opening-embedded-music-manifest.json").read_text())
    control_counts, f8_locations = [], []
    for channel in source["channels"]:
        controls = [e for e in channel["events"] if e["kind"] == "control"]
        f8 = [e for e in controls if e["opcode"] == 248]
        require(len(f8) == 1 and f8[0]["operands"] == "" and f8[0]["handler"] == 0xa96, "oneF8zerooperandperchannel")
        require(all(e["opcode"] != 247 for e in controls), "noF7inobservedfirstpass")
        control_counts.append(channel["controlCounts"])
        f8_locations.append({"channel": channel["channel"], "segmentOffset": f8[0]["offset"]})
    patch_targets = [144, 386, 430, 826, 870]
    patches = [opening[0x93a0 + t:0x93a0 + t + 22] for t in patch_targets]
    require(all(len(p) == 22 and p[21] for p in patches), "fiveenabledactualpatchviews")
    scenarios = []
    for scenario in ("fiveactualpatches+null", "actualpatches+explicitglide"):
        channels = tuple(model.SecondaryChannel(patch=p, flags=192, aux=131, wave=WaveState(0),
                                                base_pitch=0x1202, pitch_cache=0x3202,
                                                base_levels=(20, 8), level_cache=(148, 72)) for p in patches)
        channels += (model.SecondaryChannel(),)
        if scenario.endswith("explicitglide"):
            channels = channels[:3] + (model.SecondaryChannel(aux=68, wave=WaveState(128, tick=91), depth=32767,
                                                             base_pitch=0x1202, pitch_cache=0x3202),) + channels[4:]
        global_tick, shared = 65530, 893
        steps, requests, path_counts, hashes = [], [0] * 6, {"null": 0, "1110": 0, "glide": 0}, []
        for _ in range(512):
            result = model.secondary_step(channels, global_tick, shared)
            require(result.global_tick == (global_tick + 1) % 65536, "onepostlooptickincludingwrap")
            require(tuple(sorted(result.writes, key=lambda w: w[0])) == result.writes, "fixedchannelrequestorder")
            for i, (old, new, path) in enumerate(zip(channels, result.channels, result.paths)):
                path_counts[path] += 1
                local = tuple((a, v) for ch, a, v in result.writes if ch == i)
                requests[i] += len(local)
                if path == "glide":
                    expected = reference_glide(old, i)
                    require((new.wave.phase, new.aux, new.base_pitch, new.pitch_cache, local) == expected, "composedglidepreservessourceorder")
                    require(new.wave.tick == old.wave.tick, "composedglidenotick")
                elif path == "null":
                    require(new == old and not local, "nullunmodifiedevenafterglidefinishes")
                elif new.wave.tick != old.wave.tick or old.patch:
                    #Independentpitch/volumerequestvalues for activepost1110calls arealreadycheckedbyprioraudit;
                    # hereassert6channelidentity and baseunchanged, notclaimindependentCPU.
                    require(new.base_pitch == old.base_pitch and new.flags == old.flags, "1110baseflagsinvariant")
            entry = {"tickBefore": global_tick, "tickAfter": result.global_tick, "seed": result.shared_seed,
                     "paths": result.paths, "writes": result.writes, "states": [asdict(c) | {"patch": c.patch.hex() if c.patch is not None else None} for c in result.channels]}
            steps.append(entry)
            channels, global_tick, shared = result.channels, result.global_tick, result.shared_seed
        encoded = json.dumps(steps, sort_keys=True, separators=(",", ":")).encode("ascii")
        scenarios.append({"scenario": scenario, "services": 512, "channelSlots": 3072,
                          "requestsByChannel": requests, "paths": path_counts,
                          "endGlobalTick": global_tick, "endSharedSeed": shared,
                          "sha256": hashlib.sha256(encoded).hexdigest(), "first2": steps[:2], "last2": steps[-2:]})
    report = {"kind": "conditional-sixchannel-secondary+glide-NOT-WAV", "sources": source["sources"],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
              "nearCalls": CALLS, "anchors": ANCHORS, "glideDepthTable13Words": model.GLIDE_DEPTHS,
              "glideDepthSha256": GLIDE_SHA, "controlTable21Sha256": CONTROL_SHA,
              "independentGlideCases": 20000, "matchingGlideCases": matching, "matchingGlideFaults": faults,
              "sourceMutationNegatives": 9, "actualFirstPassControlCounts": control_counts,
              "actualF8Locations": f8_locations, "actualFirstPassF7Count": 0,
              "syntheticScenarios": scenarios,
              "limits": ["NoWAV/OPL/PCM/audio/originalexecution. 5d2zeroonly;nonzerofaderejected notsilentlyskipped.",
                         "6channelsfixedorder,5ce++afterloop,5d0sharednotperchannel. wave.seedtransportafter1110isglobalobservationnotphysicalchannel;glide/nullpreservetransportslot.",
                         "ActualfourfirstpassesuseoneF8each(nooperands),noF7initializer. NOclaimglideabsentfromalltracks/controlentry/priorstate. A4Dsourcepinned/tabledecoded,fullinitializerABFvolume resetnotimplemented.",
                         "Aux40 gliderawFAC(no1016fix)direct103d(no1030patchdepth). No20tickincrement orvolumeupdate;on7fffcommitrequestedAX(notcachekeybit)andclearaux40.",
                         "Two512service6channelmixedscenarios6144slotsaresynthetic,NOTactualopeningIRQ/tick/inputstates. ExplicitflagsC0/aux83/base1202/cache3202/levels20,8/caches148,72/phase0/direction1/global65530/seed893;glideoverridechannel3aux44/speed128/tick91/depth32767.",
                         "Needprimarynotecountdown/F0/F4/control/driverinit/globalIRQpendingordering/callback/reentry/lifetimecompositionthenfaithfulOPLofflinePCM renderer. No songsoundacceptance.",
                         "No originalCOMEXE/BIOS/saves/researchwrites/install/commit/push/runtime/menu/manualnameschanges. Scalarformulas/sourcehashesNOTCPUemulationproof."]}
    (output / "opening-music-secondary-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS secondaryaudit:7bodies/6calls/3anchors/13+21tables;20000glide(%dfaults)/9mutations;4actualF8zeroF7;2synthetic6channel512services;NO WAV" % faults)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
