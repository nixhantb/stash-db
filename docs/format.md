# Record format

All integers are unsigned and little-endian.

| Offset | Size | Field        | Rules                     |
|--------|------|--------------|---------------------------|
| 0      | 1    | type         | 0x01 = put, 0x02 = delete |
| 1      | 2    | key length K | 1 to 1024                 |
| 3      | 4    | value length V | 0 to 10485760; 0 for delete |
| 7      | K    | key          | raw bytes                 |
| 7 + K  | V    | value        | raw bytes                 |

Total length: 7 + K + V