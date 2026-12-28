using System;
using System.Collections.Generic;
using System.Text;

namespace KeePassFerry
{
    /// <summary>
    /// Erzeugt QR-Codes nach ISO/IEC 18004: Text als Bytes (UTF-8), Fehlerkorrektur M, Version 1 bis 25 (bis 997 Bytes)
    /// </summary>
    internal sealed class QrCode
    {
        // Je Version: Korrekturbytes je Block und Anzahl der Blöcke (Fehlerkorrektur M)
        private static readonly int[] EccPerBlock =
            { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28 };
        private static readonly int[] Blocks =
            { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21 };

        private readonly bool[,] _dark; // [Zeile, Spalte]
        private readonly bool[,] _fixed; // Suchmuster, Takt, Format: keine Daten, keine Maske
        private readonly int _version;

        internal int Size { get; private set; }

        internal bool IsDark(int row, int column)
        {
            return _dark[row, column];
        }

        /// <summary>null, wenn der Text nicht hineinpasst</summary>
        internal static QrCode Encode(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            for (int version = 1; version <= Blocks.Length; version++)
            {
                int capacity = RawBits(version) / 8 - EccPerBlock[version - 1] * Blocks[version - 1];
                int countBits = version < 10 ? 8 : 16;
                if (4 + countBits + data.Length * 8 <= capacity * 8) return new QrCode(version, Pack(data, countBits, capacity));
            }
            return null;
        }

        private QrCode(int version, byte[] data)
        {
            _version = version;
            Size = 17 + 4 * version;
            _dark = new bool[Size, Size];
            _fixed = new bool[Size, Size];
            DrawPatterns();
            PlaceData(Interleave(data));
            int best = 0, bestPenalty = int.MaxValue;
            for (int mask = 0; mask < 8; mask++)
            {
                ApplyMask(mask);
                DrawFormat(mask);
                int penalty = Penalty();
                if (penalty < bestPenalty) { best = mask; bestPenalty = penalty; }
                ApplyMask(mask); // zweimal angewandt hebt sich die Maske auf
            }
            ApplyMask(best);
            DrawFormat(best);
        }

        // ---------- Daten ----------

        // Module, die nach Abzug der festen Muster für Daten und Korrektur bleiben
        private static int RawBits(int version)
        {
            int bits = (16 * version + 128) * version + 64;
            if (version >= 2)
            {
                int align = version / 7 + 2;
                bits -= (25 * align - 10) * align - 55;
                if (version >= 7) bits -= 36;
            }
            return bits;
        }

        // Kennung "Bytes", Länge, Daten, Ende, danach die vorgeschriebenen Füllbytes
        private static byte[] Pack(byte[] data, int countBits, int capacity)
        {
            var bits = new List<bool>();
            Append(bits, 4, 4);
            Append(bits, data.Length, countBits);
            foreach (byte b in data) Append(bits, b, 8);
            Append(bits, 0, Math.Min(4, capacity * 8 - bits.Count));
            Append(bits, 0, (8 - bits.Count % 8) % 8);
            for (int fill = 0xEC; bits.Count < capacity * 8; fill ^= 0xEC ^ 0x11) Append(bits, fill, 8);
            var packed = new byte[capacity];
            for (int i = 0; i < bits.Count; i++)
                if (bits[i]) packed[i / 8] |= (byte)(0x80 >> (i % 8));
            return packed;
        }

        private static void Append(List<bool> bits, int value, int count)
        {
            for (int i = count - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0);
        }

        // In Blöcke teilen, Korrekturbytes anhängen, spaltenweise auslesen. Hintere Blöcke sind ein Datenbyte länger
        private byte[] Interleave(byte[] data)
        {
            int blocks = Blocks[_version - 1];
            int ecc = EccPerBlock[_version - 1];
            int raw = RawBits(_version) / 8;
            int shortBlocks = blocks - raw % blocks;
            int shortData = raw / blocks - ecc;
            byte[] divisor = Divisor(ecc);
            var dataBlocks = new byte[blocks][];
            var eccBlocks = new byte[blocks][];
            for (int i = 0, pos = 0; i < blocks; i++)
            {
                dataBlocks[i] = new byte[shortData + (i < shortBlocks ? 0 : 1)];
                Array.Copy(data, pos, dataBlocks[i], 0, dataBlocks[i].Length);
                pos += dataBlocks[i].Length;
                eccBlocks[i] = Remainder(dataBlocks[i], divisor);
            }
            var result = new List<byte>(raw);
            for (int i = 0; i <= shortData; i++)
                foreach (byte[] block in dataBlocks)
                    if (i < block.Length) result.Add(block[i]);
            for (int i = 0; i < ecc; i++)
                foreach (byte[] block in eccBlocks) result.Add(block[i]);
            return result.ToArray();
        }

        // ---------- Reed-Solomon über GF(2^8) mit dem Polynom 0x11D ----------

        private static byte Multiply(byte x, byte y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return (byte)z;
        }

        private static byte[] Divisor(int degree)
        {
            var result = new byte[degree];
            result[degree - 1] = 1;
            byte root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    result[j] = Multiply(result[j], root);
                    if (j + 1 < degree) result[j] ^= result[j + 1];
                }
                root = Multiply(root, 2);
            }
            return result;
        }

        private static byte[] Remainder(byte[] data, byte[] divisor)
        {
            var result = new byte[divisor.Length];
            foreach (byte b in data)
            {
                byte factor = (byte)(b ^ result[0]);
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[result.Length - 1] = 0;
                for (int i = 0; i < result.Length; i++) result[i] ^= Multiply(divisor[i], factor);
            }
            return result;
        }

        // ---------- Muster ----------

        private void Set(int row, int column, bool dark)
        {
            _dark[row, column] = dark;
            _fixed[row, column] = true;
        }

        private void DrawPatterns()
        {
            for (int i = 0; i < Size; i++)
            {
                Set(6, i, i % 2 == 0);
                Set(i, 6, i % 2 == 0);
            }
            DrawFinder(3, 3);
            DrawFinder(3, Size - 4);
            DrawFinder(Size - 4, 3);

            int[] align = AlignmentPositions();
            for (int i = 0; i < align.Length; i++)
                for (int j = 0; j < align.Length; j++)
                {
                    bool corner = (i == 0 && j == 0) || (i == 0 && j == align.Length - 1) || (i == align.Length - 1 && j == 0);
                    if (corner) continue;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            Set(align[i] + dy, align[j] + dx, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
            DrawFormat(0);
            if (_version >= 7) DrawVersion();
        }

        private void DrawFinder(int row, int column)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int r = row + dy, c = column + dx;
                    if (r < 0 || c < 0 || r >= Size || c >= Size) continue;
                    int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    Set(r, c, distance != 2 && distance != 4);
                }
        }

        private int[] AlignmentPositions()
        {
            if (_version == 1) return new int[0];
            int count = _version / 7 + 2;
            int step = (_version * 4 + count * 2 + 1) / (count * 2 - 2) * 2;
            var result = new int[count];
            result[0] = 6;
            for (int i = count - 1, pos = Size - 7; i >= 1; i--, pos -= step) result[i] = pos;
            return result;
        }

        // Fehlerkorrektur M hat die Kennung 0; 10 Prüfbits (BCH) und die vorgeschriebene Maske
        private void DrawFormat(int mask)
        {
            int rem = mask;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int bits = (mask << 10 | rem) ^ 0x5412;
            for (int i = 0; i < 15; i++)
            {
                bool dark = ((bits >> i) & 1) != 0;
                // um das Suchmuster oben links
                if (i < 6) Set(i, 8, dark);
                else if (i < 8) Set(i + 1, 8, dark);
                else if (i == 8) Set(8, 7, dark);
                else Set(8, 14 - i, dark);
                // zweite Fassung oben rechts und unten links
                if (i < 8) Set(8, Size - 1 - i, dark);
                else Set(Size - 15 + i, 8, dark);
            }
            Set(Size - 8, 8, true);
        }

        private void DrawVersion()
        {
            int rem = _version;
            for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            int bits = _version << 12 | rem;
            for (int i = 0; i < 18; i++)
            {
                bool dark = ((bits >> i) & 1) != 0;
                Set(i / 3, Size - 11 + i % 3, dark);
                Set(Size - 11 + i % 3, i / 3, dark);
            }
        }

        // In Doppelspalten von rechts nach links, abwechselnd auf- und abwärts; die Taktspalte 6 wird ausgelassen
        private void PlaceData(byte[] data)
        {
            int bit = 0;
            for (int right = Size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                bool up = ((right + 1) & 2) == 0;
                for (int i = 0; i < Size; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        int row = up ? Size - 1 - i : i, column = right - j;
                        if (_fixed[row, column] || bit >= data.Length * 8) continue;
                        _dark[row, column] = ((data[bit / 8] >> (7 - bit % 8)) & 1) != 0;
                        bit++;
                    }
            }
        }

        private void ApplyMask(int mask)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (!_fixed[y, x] && Masked(mask, x, y)) _dark[y, x] = !_dark[y, x];
        }

        private static bool Masked(int mask, int x, int y)
        {
            switch (mask)
            {
                case 0: return (x + y) % 2 == 0;
                case 1: return y % 2 == 0;
                case 2: return x % 3 == 0;
                case 3: return (x + y) % 3 == 0;
                case 4: return (x / 3 + y / 2) % 2 == 0;
                case 5: return x * y % 2 + x * y % 3 == 0;
                case 6: return (x * y % 2 + x * y % 3) % 2 == 0;
                default: return ((x + y) % 2 + x * y % 3) % 2 == 0;
            }
        }

        // Bewertung für die Wahl der Maske: gleichfarbige Reihen, 2x2-Flächen, Folgen wie im Suchmuster, Hell-Dunkel-Verhältnis
        private int Penalty()
        {
            int penalty = 0, dark = 0;
            for (int direction = 0; direction < 2; direction++)
                for (int line = 0; line < Size; line++)
                {
                    int run = 0, history = 0;
                    bool last = false;
                    for (int i = 0; i < Size; i++)
                    {
                        bool now = direction == 0 ? _dark[line, i] : _dark[i, line];
                        run = i > 0 && now == last ? run + 1 : 1;
                        last = now;
                        if (run == 5) penalty += 3;
                        else if (run > 5) penalty++;
                        history = (history << 1 | (now ? 1 : 0)) & 0x7FF;
                        if (i >= 10 && (history == 0x5D0 || history == 0x05D)) penalty += 40;
                    }
                }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool now = _dark[y, x];
                    if (now) dark++;
                    if (y > 0 && x > 0 && now == _dark[y - 1, x] && now == _dark[y, x - 1] && now == _dark[y - 1, x - 1]) penalty += 3;
                }
            return penalty + Math.Abs(dark * 20 - Size * Size * 10) / (Size * Size) * 10;
        }
    }
}
