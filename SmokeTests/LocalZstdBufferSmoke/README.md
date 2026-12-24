# Local Zstandard raw/RLE buffer subset

EncodingService.CompressBuffer generates genuine Zstandard single-segment frames with known content size, raw blocks and run-length encoded blocks. The documented levels -7 to 22 select a bounded repeated-run threshold, not the full Zstd entropy compressor. DecompressBuffer and GetDecompressedBufferSize validate and decode only this interoperable bounded subset, rejecting unsupported compressed blocks, checksums, dictionaries, unknown sizes and multiple frames rather than returning incorrect bytes. Local input/output/decompressed buffer limits remain 1 MiB. The fixture tests exact binary bytes including NUL, empty input, repeated/mixed data, known independent raw frame and unsupported independent entropy-compressed frame, bounds and invalid inputs. It emits actual runtime-generated standard frames for optional independent zstd CLI validation. No runtime native or network dependency was added.

References:
- https://create.roblox.com/docs/reference/engine/classes/EncodingService
- https://github.com/facebook/zstd/blob/dev/doc/zstd_compression_format.md
