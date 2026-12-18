"""Minimal PNG decoding (RGB/RGBA 8-bit non-interlaced) and texture sampling."""

import struct
import zlib


def decode_png(data):
    """Decode PNG to (width, height, bytes) where bytes is RGBA."""
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("Not a PNG")
    offset = 8
    header = None
    compressed = bytearray()
    while offset + 12 <= len(data):
        size = struct.unpack_from(">I", data, offset)[0]
        kind = data[offset + 4:offset + 8]
        end = offset + 12 + size
        if end > len(data):
            raise ValueError("Truncated PNG chunk")
        payload = memoryview(data)[offset + 8:end - 4]
        crc_stored = struct.unpack_from(">I", data, end - 4)[0]
        crc_calc = zlib.crc32(payload, zlib.crc32(kind))
        if crc_calc != crc_stored:
            raise ValueError("PNG CRC mismatch")
        if kind == b"IHDR":
            header = struct.unpack(">2I5B", payload)
        elif kind == b"IDAT":
            compressed.extend(payload)
        elif kind == b"IEND":
            break
        elif bytes(kind[:1]).isupper():
            raise ValueError(f"Unsupported critical chunk: {kind}")
        offset = end
    if header is None:
        raise ValueError("Missing IHDR")
    width, height, depth, color, compression, filtering, interlace = header
    if depth != 8 or color not in (2, 6) or (compression, filtering, interlace) != (0, 0, 0):
        raise ValueError("Only non-interlaced RGB8/RGBA8 supported")
    channels = 3 if color == 2 else 4
    stride = width * channels
    expected = height * (stride + 1)
    decoder = zlib.decompressobj()
    raw = decoder.decompress(bytes(compressed), expected + 1)
    if len(raw) != expected:
        raise ValueError("Decompressed size mismatch")
    # Unfilter scanlines
    pixels = bytearray()
    previous = bytearray(stride)
    for y in range(height):
        start = y * (stride + 1)
        mode = raw[start]
        row = bytearray(raw[start + 1:start + 1 + stride])
        if mode > 4:
            raise ValueError(f"Invalid filter type {mode}")
        for x in range(stride):
            if mode == 0:
                pass
            elif mode == 1:  # Sub
                left = row[x - channels] if x >= channels else 0
                row[x] = (row[x] + left) & 255
            elif mode == 2:  # Up
                row[x] = (row[x] + previous[x]) & 255
            elif mode == 3:  # Average
                left = row[x - channels] if x >= channels else 0
                row[x] = (row[x] + (left + previous[x]) // 2) & 255
            elif mode == 4:  # Paeth
                left = row[x - channels] if x >= channels else 0
                up = previous[x]
                up_left = previous[x - channels] if x >= channels else 0
                p = left + up - up_left
                pa = abs(p - left)
                pb = abs(p - up)
                pc = abs(p - up_left)
                if pa <= pb and pa <= pc:
                    predictor = left
                elif pb <= pc:
                    predictor = up
                else:
                    predictor = up_left
                row[x] = (row[x] + predictor) & 255
        if channels == 4:
            pixels.extend(row)
        else:
            for x in range(0, stride, 3):
                pixels.extend(row[x:x + 3] + b"\xff")
        previous = row
    return width, height, bytes(pixels)


def sample_texture(pixels, width, height, u, v, radius=2):
    """Sample texture at UV coordinate with neighborhood averaging.

    Averages a (2*radius+1)² box of texels around the sample point.
    This simulates mipmapping and eliminates high-frequency noise
    (stippling) from point-sampling large textures at high voxel
    resolutions. radius=0 gives original point sampling.

    Returns (r, g, b, a) — alpha is included so callers can alpha-blend
    semi-transparent textures (e.g. fr3d livery decals) with a base color.
    """
    px = min(width - 1, max(0, int((u % 1.0) * width)))
    py = min(height - 1, max(0, int((v % 1.0) * height)))

    if radius <= 0:
        offset = (py * width + px) * 4
        return pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]

    r_total = g_total = b_total = a_total = 0
    count = 0
    for dy in range(-radius, radius + 1):
        for dx in range(-radius, radius + 1):
            nx = min(width - 1, max(0, px + dx))
            ny = min(height - 1, max(0, py + dy))
            offset = (ny * width + nx) * 4
            r_total += pixels[offset]
            g_total += pixels[offset + 1]
            b_total += pixels[offset + 2]
            a_total += pixels[offset + 3]
            count += 1
    return r_total // count, g_total // count, b_total // count, a_total // count
