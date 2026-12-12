"""Check the installed Hybrid Remake 0.34 translation tables over ADB."""
import json
import re
import subprocess
from pathlib import Path
from build_translations import parse_rsrc_opt_translation_raw

def adb(*args):
    return subprocess.check_output(["adb", *args])

def unpack(blob, locale):
    _, _, _, _, props, _ = parse_rsrc_opt_translation_raw(blob)
    assert props["locale"] == locale
    buckets, strings = props["bucket_table"], props["strings"]
    messages = []
    for offset in props["hash_table"]:
        if offset != 0xffffffff:
            for index in range(buckets[offset]):
                pos = offset + 2 + 4 * index
                _, start, length, raw = buckets[pos:pos+4]
                assert length == raw and start + length <= len(strings)
                messages.append(strings[start:start+length].decode().rstrip("\0"))
    return messages

def main():
    delta = json.loads((Path(__file__).resolve().parents[1] / "translations/delta-0.34.json").read_text(encoding="utf-8"))
    assert len(delta) == len({row["zh"] for row in delta}) == 203
    apk = adb("shell", "pm", "path", "com.pvzh.rmk").decode().strip().removeprefix("package:")
    if not re.fullmatch(r"/data/app/[-A-Za-z0-9_~./=]+/base.apk", apk):
        raise RuntimeError("Expected one installed APK")
    def read(name):
        return adb("exec-out", "unzip", "-p", apk, "assets/Asset/Translate/" + name)
    print(adb("shell", "getprop", "ro.product.model").decode().strip(), adb("shell","sha256sum",apk).decode().split()[0])
    cards = json.loads(read("heagon_level_cards.json"))
    assert len(cards) == 675
    for locale in ("en","vi"):
        messages = unpack(read(f"Translate.{locale}.translation"), locale)
        extras = json.loads(read(f"heagon_extra_{locale}.json"))
        assert len(messages) == 4122 and not any(re.search("[一-鿿]", s) for s in messages)
        for index, row in enumerate(delta):
            text = row[locale]
            assert text and not re.search("[一-鿿]", text)
            assert extras[row["zh"]] == text, (locale, index)
            if index < 185:
                assert text in messages, (locale, index)
            marker = r"\{[^}]+\}|\[/?[a-zA-Z]+[^\]]*\]"
            assert re.findall(marker, text) == re.findall(marker, row["zh"]), (locale, index)
        print(f"{locale}: {len(messages)} catalog entries, {len(extras)} runtime strings, {len(cards)} cards, {len(delta)}/203 changes OK")

if __name__ == "__main__":
    main()
