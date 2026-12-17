"""Generate art in a map package or in the UnityMapRendering workspace."""

import json
from collections.abc import Callable
from math import exp, hypot
from pathlib import Path
from random import Random

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
FOG_PACKAGE = "com.codingriver.fogofwar"
REGION_PACKAGE = "com.codingriver.mapregions"


def package_root(package_id: str) -> Path | None:
    manifest = ROOT / "package.json"
    if manifest.is_file():
        package = json.loads(manifest.read_text(encoding="utf-8"))
        return ROOT if package["name"] == package_id else None
    return ROOT / "Packages" / package_id


def smoothstep(low: float, high: float, value: float) -> float:
    fraction = min(1.0, max(0.0, (value - low) / (high - low)))
    return fraction * fraction * (3.0 - 2.0 * fraction)


def periodic_noise(size: int, cells: int, random: Random) -> Image.Image:
    values = [[random.random() for _ in range(cells)] for _ in range(cells)]
    # Two wrapped cells on all sides supply the bicubic footprint at each seam.
    padded = Image.new("F", (cells + 4, cells + 4))
    padded.putdata(
        [values[y % cells][x % cells] for y in range(-2, cells + 2) for x in range(-2, cells + 2)]
    )
    return padded.resize(
        (size, size), Image.Resampling.BICUBIC, box=(2, 2, cells + 2, cells + 2)
    )


def cloud_texture(seed: int, cells: int) -> Image.Image:
    size = 512
    random = Random(seed)
    octaves = [periodic_noise(size, cells * (2 ** level), random) for level in range(4)]
    weights = (0.53, 0.27, 0.14, 0.06)
    rgba = bytearray()
    for samples in zip(*(octave.get_flattened_data() for octave in octaves)):
        field = sum(weight * sample for weight, sample in zip(weights, samples))
        cloud = smoothstep(0.19, 0.81, field)
        # The first texture also derives alpha from luminance on import. Keep the
        # diffuse clouds light so the existing shadow blend has no clipped pockets.
        luminance = round(255 * (0.87 + 0.12 * cloud))
        opacity = round(255 * (0.86 + 0.13 * cloud))
        rgba.extend((luminance, luminance, luminance, opacity))
    return Image.frombytes("RGBA", (size, size), bytes(rgba))


def white_alpha_texture(width: int, height: int, alpha: Callable[[int, int], float]) -> Image.Image:
    rgba = bytearray()
    for y in range(height):
        for x in range(width):
            opacity = round(255 * max(0.0, min(1.0, alpha(x, y))))
            rgba.extend((255, 255, 255, opacity))
    return Image.frombytes("RGBA", (width, height), bytes(rgba))


def territory_profile() -> Image.Image:
    def alpha(_: int, y: int) -> float:
        # Both territory materials sample the crest 3.5 texels above the UV origin.
        v = (63.5 - y) / 64.0
        distance = abs(v - 3.5 / 64.0)
        core = 0.76 * exp(-((distance / 0.070) ** 2))
        halo = 0.24 * exp(-((distance / 0.275) ** 2))
        return (core + halo) * (1.0 - smoothstep(0.68, 0.98, v))

    return white_alpha_texture(64, 64, alpha)


def city_stroke(distance: float) -> float:
    # Distance is measured outward from the contour in units of the sprite width.
    core = 0.77 * (1.0 - smoothstep(0.075, 0.18, distance))
    halo = 0.23 * (1.0 - smoothstep(0.08, 0.49, distance))
    return core + halo


def outer_corner_alpha(x: int, y: int) -> float:
    # Centre pivot. The two arms leave the pivot towards the left and down.
    u = (x + 0.5) / 50.0 - 1.0
    v = 1.0 - (y + 0.5) / 50.0
    if u < 0.0 and v < 0.0:
        return 0.0
    return city_stroke(hypot(max(u, 0.0), max(v, 0.0)))


def inner_corner_alpha(x: int, y: int) -> float:
    # Top-right pivot. The same profile meets the adjoining strips on both sides.
    left = 1.0 - (x + 0.5) / 50.0
    down = (y + 0.5) / 50.0
    return city_stroke(min(left, down))


def main() -> None:
    textures: dict[Path, Image.Image] = {}

    fog = package_root(FOG_PACKAGE)
    if fog is not None:
        folder = fog / "Runtime/Textures"
        textures[folder / "FogCloudLayerA.tga"] = cloud_texture(seed=317, cells=5)
        textures[folder / "FogCloudLayerB.tga"] = cloud_texture(seed=823, cells=8)

    regions = package_root(REGION_PACKAGE)
    if regions is not None:
        folder = regions / "Runtime"
        textures[folder / "Textures/TerritoryOutlineProfile.png"] = territory_profile()
        textures[folder / "Sprites/CityOutlineSegment.png"] = white_alpha_texture(
            50, 50, lambda _x, y: city_stroke((y + 0.5) / 50.0)
        )
        textures[folder / "Sprites/CityOutlineOuterCorner.png"] = white_alpha_texture(
            100, 100, outer_corner_alpha
        )
        textures[folder / "Sprites/CityOutlineInnerCorner.png"] = white_alpha_texture(
            50, 50, inner_corner_alpha
        )

    if not textures:
        raise ValueError("The repository must contain a fog or map regions package.")
    for path, texture in textures.items():
        texture.save(path)
        print(path.relative_to(ROOT).as_posix())


if __name__ == "__main__":
    main()
