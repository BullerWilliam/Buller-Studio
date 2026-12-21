import shutil
import stat
from zipfile import ZipInfo


def entry(archive, name, size, mode=0o644):
    info = ZipInfo(name, date_time=(1980, 1, 1, 0, 0, 0))
    info.create_system = 3
    info.external_attr = (stat.S_IFREG | mode) << 16
    info.compress_type = archive.compression
    info.file_size = size
    return info


def write_file(archive, file, name, mode=0o644):
    with file.open("rb") as source, archive.open(entry(archive, name, file.stat().st_size, mode), "w") as target:
        shutil.copyfileobj(source, target)


def write_bytes(archive, data, name):
    archive.writestr(entry(archive, name, len(data)), data)
