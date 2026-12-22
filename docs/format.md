# Record format

All integers are unsigned and little-endian.
DB needs a way to turn records into bytes so they can be stored on disk, and then reconstruct them when reading the data back.

## Byte map

| Offset | Size | Field          | Rules                       |
|--------|------|----------------|-----------------------------|
| 0      | 1    | type           | 0x01 = put, 0x02 = delete   |
| 1      | 2    | key length K   | 1 to 1024                   |
| 3      | 4    | value length V | 0 to 10485760; 0 for delete |
| 7      | K    | key            | raw bytes                   |
| 7 + K  | V    | value          | raw bytes                   |

Total length: 7 + K + V

## Example: put `name` = `Alice`

```text
01 04 00 05 00 00 00 6E 61 6D 65 41 6C 69 63 65
```

| Offset | Bytes            | Meaning          |
|--------|------------------|------------------|
| 0      | `01`             | type: put        |
| 1      | `04 00`          | key length: 4    |
| 3      | `05 00 00 00`    | value length: 5  |
| 7      | `6E 61 6D 65`    | key: `name`      |
| 11     | `41 6C 69 63 65` | value: `Alice`   |

Total length: 7 + 4 + 5 = 16 bytes
