import struct


def pe_fixture(flags=0x22):
    image = bytearray(1024)
    image[:2] = b"MZ"
    struct.pack_into("<I", image, 60, 64)
    image[64:68] = b"PE\0\0"
    struct.pack_into("<HHIIIHH", image, 68, 0x8664, 1, 0, 0, 0, 240, flags)
    struct.pack_into("<H", image, 88, 0x20b)
    struct.pack_into("<I", image, 88 + 16, 0x1000)
    struct.pack_into("<II", image, 88 + 32, 4096, 512)
    struct.pack_into("<II", image, 88 + 56, 8192, 512)
    struct.pack_into("<H", image, 88 + 68, 2)
    struct.pack_into("<8sIIIIIIHHI", image, 328, b".text", 512, 0x1000, 512, 512, 0, 0, 0, 0, 0x60000020)
    return bytes(image)
