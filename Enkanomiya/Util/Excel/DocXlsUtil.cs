using System.Buffers.Binary;
using System.Text;

namespace QuanLyNhaHangMVC.Util.Excel;

// Đọc file .xls (Excel 97–2003, định dạng mà CUKCUK và nhiều phần mềm cũ xuất ra), tự viết theo đặc tả công khai của Microsoft:
//  Lớp 1 - File kép OLE2 (MS-CFB): file chia thành các sector, có bảng cấp phát (FAT) như một ổ đĩa nhỏ; lấy ra luồng "Workbook".
//  Lớp 2 - Bản ghi BIFF8 (MS-XLS): đọc tên trang, bảng chuỗi dùng chung (SST), định dạng ô và giá trị từng ô.
public static class DocXlsUtil
{
    public static SoExcel Doc(byte[] duLieu, int gioiHanDong)
    {
        var fileKep = new FileKep(duLieu);
        if (fileKep.CoLuong("EncryptedPackage") || fileKep.CoLuong("EncryptionInfo"))
            throw new ArgumentException("File Excel đang đặt mật khẩu. Vui lòng mở file, bỏ mật khẩu rồi tải lại.");
        var luong = fileKep.DocLuong("Workbook");
        if (luong == null)
        {
            if (fileKep.CoLuong("Book"))
                throw new ArgumentException("File được lưu bằng Excel 5.0/95 (quá cũ). Vui lòng mở file và lưu lại dạng .xlsx hoặc Excel 97-2003 (.xls).");
            if (fileKep.CoLuong("WordDocument")) throw new ArgumentException("Đây là file Word (.doc), không phải file Excel.");
            if (fileKep.CoLuong("PowerPoint Document")) throw new ArgumentException("Đây là file PowerPoint (.ppt), không phải file Excel.");
            throw new ArgumentException("File .xls không có dữ liệu bảng tính (thiếu luồng Workbook).");
        }
        return new DocBiff8(luong, gioiHanDong).Doc();
    }

    // ---------------- Lớp 1: file kép OLE2 ----------------
    private sealed class FileKep
    {
        private const uint KetThucChuoi = 0xFFFFFFFE;
        private const uint SectorTrong = 0xFFFFFFFF;
        private readonly byte[] _d;
        private readonly int _coSector;
        private readonly uint[] _fat;
        private readonly uint _nguongMini;
        private readonly List<(string Ten, int Loai, uint BatDau, long KichThuoc)> _thuMuc = new();
        private byte[]? _luongMini;
        private uint[]? _fatMini;

        public FileKep(byte[] d)
        {
            _d = d;
            if (d.Length < 512 || BinaryPrimitives.ReadUInt64LittleEndian(d) != 0xE11AB1A1E011CFD0)
                throw new ArgumentException("File .xls không đúng định dạng Excel 97-2003.");
            var dichSector = U16(0x1E);
            if (dichSector is not (9 or 12)) throw new ArgumentException("File .xls bị hỏng (kích thước sector không hợp lệ).");
            _coSector = 1 << dichSector;
            _nguongMini = U32(0x38) == 0 ? 4096 : U32(0x38);

            // Danh sách sector chứa FAT: 109 mục đầu nằm trong phần đầu file, phần còn lại nằm trong chuỗi sector DIFAT.
            var dsSectorFat = new List<uint>();
            for (var i = 0; i < 109; i++) ThemNeuHopLe(dsSectorFat, U32(0x4C + i * 4));
            var difat = U32(0x44);
            var dem = 0;
            while (difat < 0xFFFFFFFA && dem++ < 50_000)
            {
                var o = ViTri(difat);
                if (o < 0 || o + _coSector > _d.Length) break;
                var soMuc = _coSector / 4 - 1;
                for (var i = 0; i < soMuc; i++) ThemNeuHopLe(dsSectorFat, U32(o + i * 4));
                difat = U32(o + soMuc * 4);
            }
            var fat = new List<uint>();
            foreach (var s in dsSectorFat)
            {
                var o = ViTri(s);
                if (o < 0 || o >= _d.Length) continue;
                for (var i = 0; i < _coSector / 4 && o + i * 4 + 4 <= _d.Length; i++) fat.Add(U32(o + i * 4));
            }
            _fat = fat.ToArray();

            // Thư mục: mỗi mục 128 byte gồm tên (UTF-16), loại, sector bắt đầu và kích thước luồng.
            var thuMuc = DocChuoiSector(U32(0x30), long.MaxValue);
            for (var o = 0; o + 128 <= thuMuc.Length; o += 128)
            {
                var doDaiTen = BinaryPrimitives.ReadUInt16LittleEndian(thuMuc.AsSpan(o + 64));
                var loai = thuMuc[o + 66];
                if (loai == 0 || doDaiTen < 2 || doDaiTen > 64) continue;
                var ten = Encoding.Unicode.GetString(thuMuc, o, doDaiTen - 2);
                var batDau = BinaryPrimitives.ReadUInt32LittleEndian(thuMuc.AsSpan(o + 116));
                var kichThuoc = (long)BinaryPrimitives.ReadUInt32LittleEndian(thuMuc.AsSpan(o + 120));
                _thuMuc.Add((ten, loai, batDau, kichThuoc));
            }
            var goc = _thuMuc.FirstOrDefault(x => x.Loai == 5);
            if (goc.Ten != null)
            {
                _luongMini = DocChuoiSector(goc.BatDau, goc.KichThuoc);
                var fatMini = DocChuoiSector(U32(0x3C), long.MaxValue);
                _fatMini = new uint[fatMini.Length / 4];
                for (var i = 0; i < _fatMini.Length; i++) _fatMini[i] = BinaryPrimitives.ReadUInt32LittleEndian(fatMini.AsSpan(i * 4));
            }
        }

        public bool CoLuong(string ten) => _thuMuc.Any(x => x.Loai == 2 && string.Equals(x.Ten, ten, StringComparison.OrdinalIgnoreCase));

        public byte[]? DocLuong(string ten)
        {
            var muc = _thuMuc.FirstOrDefault(x => x.Loai == 2 && string.Equals(x.Ten, ten, StringComparison.OrdinalIgnoreCase));
            if (muc.Ten == null) return null;
            if (muc.KichThuoc > 200_000_000) throw new ArgumentException("File .xls quá lớn để xử lý.");
            return muc.KichThuoc < _nguongMini ? DocMini(muc.BatDau, muc.KichThuoc) : DocChuoiSector(muc.BatDau, muc.KichThuoc);
        }

        // Đi theo chuỗi sector trong FAT; chặn vòng lặp vô hạn nếu file bị hỏng.
        private byte[] DocChuoiSector(uint batDau, long kichThuoc)
        {
            using var ra = new MemoryStream();
            var s = batDau; var daQua = new HashSet<uint>();
            while (s != KetThucChuoi && s != SectorTrong && s < 0xFFFFFFFA && ra.Length < kichThuoc)
            {
                if (!daQua.Add(s) || s >= _fat.Length) break;
                var o = ViTri(s);
                if (o < 0 || o >= _d.Length) break;
                ra.Write(_d, (int)o, (int)Math.Min(_coSector, _d.Length - o));
                s = _fat[s];
            }
            var kq = ra.ToArray();
            return kichThuoc != long.MaxValue && kq.Length > kichThuoc ? kq[..(int)kichThuoc] : kq;
        }

        // Luồng nhỏ hơn 4096 byte nằm trong "luồng mini" với sector 64 byte.
        private byte[] DocMini(uint batDau, long kichThuoc)
        {
            if (_luongMini == null || _fatMini == null) return [];
            using var ra = new MemoryStream();
            var s = batDau; var daQua = new HashSet<uint>();
            while (s != KetThucChuoi && s < 0xFFFFFFFA && ra.Length < kichThuoc)
            {
                if (!daQua.Add(s) || s >= _fatMini.Length) break;
                var o = (long)s * 64;
                if (o >= _luongMini.Length) break;
                ra.Write(_luongMini, (int)o, (int)Math.Min(64, _luongMini.Length - o));
                s = _fatMini[s];
            }
            var kq = ra.ToArray();
            return kq.Length > kichThuoc ? kq[..(int)kichThuoc] : kq;
        }

        private long ViTri(uint sector) => ((long)sector + 1) * _coSector;
        private static void ThemNeuHopLe(List<uint> ds, uint s) { if (s < 0xFFFFFFFA) ds.Add(s); }
        private ushort U16(long o) => BinaryPrimitives.ReadUInt16LittleEndian(_d.AsSpan((int)o));
        private uint U32(long o) => o + 4 <= _d.Length ? BinaryPrimitives.ReadUInt32LittleEndian(_d.AsSpan((int)o)) : SectorTrong;
    }

    // ---------------- Lớp 2: bản ghi BIFF8 ----------------
    private sealed class DocBiff8(byte[] luong, int gioiHanDong)
    {
        private const ushort BOF = 0x0809, EOF = 0x000A, CONTINUE = 0x003C, SST = 0x00FC, BOUNDSHEET = 0x0085,
            FORMAT = 0x041E, XF = 0x00E0, DATEMODE = 0x0022, FILEPASS = 0x002F, LABELSST = 0x00FD, LABEL = 0x0204,
            RSTRING = 0x00D6, NUMBER = 0x0203, RK = 0x027E, MULRK = 0x00BD, BOOLERR = 0x0205, FORMULA = 0x0006, STRING = 0x0207;

        private readonly List<string> _sst = new();
        private readonly List<int> _xfDinhDang = new();
        private readonly Dictionary<int, string> _dinhDang = new();
        private bool _he1904;

        public SoExcel Doc()
        {
            var dsTrang = new List<(string Ten, bool An, int ViTri)>();
            var o = 0;
            var (id0, _, d0) = DocBanGhi(ref o);
            if (id0 != BOF || d0.Length < 2) throw new ArgumentException("File .xls bị hỏng (không có phần đầu BIFF).");
            var phienBan = BinaryPrimitives.ReadUInt16LittleEndian(d0);
            if (phienBan != 0x0600)
                throw new ArgumentException("File .xls được lưu bằng Excel đời quá cũ (trước Excel 97). Vui lòng lưu lại dạng .xlsx.");

            // Phần chung của sổ: đọc đến bản ghi EOF đầu tiên.
            while (o < luong.Length)
            {
                var (id, viTriDau, d) = DocBanGhi(ref o);
                if (id == EOF) break;
                switch (id)
                {
                    case FILEPASS:
                        throw new ArgumentException("File Excel đang đặt mật khẩu. Vui lòng mở file, bỏ mật khẩu rồi tải lại.");
                    case DATEMODE:
                        _he1904 = d.Length >= 2 && BinaryPrimitives.ReadUInt16LittleEndian(d) == 1;
                        break;
                    case FORMAT when d.Length >= 5:
                        {
                            var p = 2;
                            _dinhDang[BinaryPrimitives.ReadUInt16LittleEndian(d)] = DocChuoiUnicode(d, ref p, true);
                            break;
                        }
                    case XF when d.Length >= 4:
                        _xfDinhDang.Add(BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(2)));
                        break;
                    case BOUNDSHEET when d.Length >= 8:
                        {
                            var viTri = (int)BinaryPrimitives.ReadUInt32LittleEndian(d);
                            var an = (d[4] & 0x03) != 0;
                            var loaiTrang = d[5];
                            var p = 6;
                            var ten = DocChuoiUnicode(d, ref p, false);
                            if (loaiTrang == 0) dsTrang.Add((ten, an, viTri));
                            break;
                        }
                    case SST:
                        DocSst(d, ref o);
                        break;
                }
            }

            var ketQua = new SoExcel { DinhDang = "xls" };
            foreach (var (ten, an, viTri) in dsTrang)
            {
                var trang = new TrangExcel { Ten = ten, An = an };
                if (viTri >= 0 && viTri < luong.Length) DocTrang(trang, viTri);
                ketQua.Trang.Add(trang);
            }
            if (ketQua.Trang.Count == 0) throw new ArgumentException("File .xls không có trang tính nào đọc được.");
            return ketQua;
        }

        private void DocTrang(TrangExcel trang, int viTri)
        {
            var o = viTri;
            var (idDau, _, _) = DocBanGhi(ref o);
            if (idDau != BOF) return;
            (int Dong, int Cot, int Xf)? choChuoi = null;
            var soO = 0;
            while (o < luong.Length)
            {
                var (id, _, d) = DocBanGhi(ref o);
                if (id == EOF) break;
                if (++soO > gioiHanDong * 300) throw new ArgumentException($"Trang \"{trang.Ten}\" có quá nhiều ô để xử lý.");
                switch (id)
                {
                    case LABELSST when d.Length >= 10:
                        {
                            var chiSo = (int)BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(6));
                            if (chiSo >= 0 && chiSo < _sst.Count) Dat(trang, d, OExcelUtil.TuChu(_sst[chiSo]));
                            break;
                        }
                    case LABEL or RSTRING when d.Length >= 9:
                        {
                            var p = 6;
                            Dat(trang, d, OExcelUtil.TuChu(DocChuoiUnicode(d, ref p, true)));
                            break;
                        }
                    case NUMBER when d.Length >= 14:
                        DatSo(trang, U16(d, 0), U16(d, 2), U16(d, 4), BitConverter.ToDouble(d, 6));
                        break;
                    case RK when d.Length >= 10:
                        DatSo(trang, U16(d, 0), U16(d, 2), U16(d, 4), GiaiMaRk(BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(6))));
                        break;
                    case MULRK when d.Length >= 6:
                        {
                            var dong = U16(d, 0); var cot = U16(d, 2);
                            for (var p = 4; p + 6 <= d.Length - 2; p += 6, cot++)
                                DatSo(trang, dong, cot, U16(d, p), GiaiMaRk(BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(p + 2))));
                            break;
                        }
                    case BOOLERR when d.Length >= 8:
                        if (d[7] == 0) trang.Dat(U16(d, 0), U16(d, 2), OExcelUtil.TuChu(d[6] != 0 ? "TRUE" : "FALSE"));
                        break;
                    case FORMULA when d.Length >= 14:
                        {
                            int dong = U16(d, 0), cot = U16(d, 2), xf = U16(d, 4);
                            if (d[12] == 0xFF && d[13] == 0xFF)
                            {
                                // Kết quả công thức không phải số: 0 = chuỗi (nằm ở bản ghi STRING kế tiếp), 1 = đúng/sai.
                                if (d[6] == 0) choChuoi = (dong, cot, xf);
                                else if (d[6] == 1) trang.Dat(dong, cot, OExcelUtil.TuChu(d[8] != 0 ? "TRUE" : "FALSE"));
                            }
                            else DatSo(trang, dong, cot, xf, BitConverter.ToDouble(d, 6));
                            break;
                        }
                    case STRING when choChuoi != null && d.Length >= 3:
                        {
                            var p = 0;
                            var chu = DocChuoiUnicode(d, ref p, true);
                            trang.Dat(choChuoi.Value.Dong, choChuoi.Value.Cot, OExcelUtil.TuChu(chu));
                            choChuoi = null;
                            break;
                        }
                }
            }
        }

        private void Dat(TrangExcel trang, byte[] d, OExcel o) => trang.Dat(U16(d, 0), U16(d, 2), o);

        private void DatSo(TrangExcel trang, int dong, int cot, int xf, double so) =>
            trang.Dat(dong, cot, OExcelUtil.TuSo(so, LaNgay(xf), _he1904));

        private bool LaNgay(int xf)
        {
            if (xf < 0 || xf >= _xfDinhDang.Count) return false;
            var ma = _xfDinhDang[xf];
            return OExcelUtil.MaDinhDangLaNgay(ma) || (_dinhDang.TryGetValue(ma, out var chuoi) && OExcelUtil.ChuoiDinhDangLaNgay(chuoi));
        }

        // RK là số nén 32 bit: bit 1 cho biết là số nguyên, bit 0 cho biết đã nhân 100.
        private static double GiaiMaRk(uint rk)
        {
            double so = (rk & 2) != 0 ? (int)rk >> 2 : BitConverter.Int64BitsToDouble((long)(rk & 0xFFFFFFFC) << 32);
            return (rk & 1) != 0 ? so / 100 : so;
        }

        // Bảng chuỗi dùng chung có thể dài hơn một bản ghi, phần dư nằm trong các bản ghi CONTINUE ngay sau.
        private void DocSst(byte[] dau, ref int o)
        {
            var doan = new List<byte[]> { dau };
            while (o + 4 <= luong.Length && BinaryPrimitives.ReadUInt16LittleEndian(luong.AsSpan(o)) == CONTINUE)
            {
                var (_, _, d) = DocBanGhi(ref o);
                doan.Add(d);
            }
            var doc = new DocNoiTiep(doan);
            doc.BoQua(4);
            var soChuoi = (int)doc.U32();
            if (soChuoi < 0 || soChuoi > 5_000_000) throw new ArgumentException("File .xls bị hỏng (bảng chữ không hợp lệ).");
            for (var i = 0; i < soChuoi && !doc.Het; i++)
            {
                var soKyTu = doc.U16();
                var co = doc.Byte();
                var soDinhDang = (co & 0x08) != 0 ? doc.U16() : 0;
                var doDaiPhienAm = (co & 0x04) != 0 ? (int)doc.U32() : 0;
                _sst.Add(doc.KyTu(soKyTu, (co & 0x01) != 0));
                doc.BoQua(soDinhDang * 4 + doDaiPhienAm);
            }
        }

        private (ushort Id, int ViTri, byte[] DuLieu) DocBanGhi(ref int o)
        {
            if (o + 4 > luong.Length) { o = luong.Length; return (EOF, o, []); }
            var id = BinaryPrimitives.ReadUInt16LittleEndian(luong.AsSpan(o));
            var doDai = BinaryPrimitives.ReadUInt16LittleEndian(luong.AsSpan(o + 2));
            var viTri = o;
            var batDau = o + 4;
            var ket = Math.Min(luong.Length, batDau + doDai);
            o = batDau + doDai;
            return (id, viTri, luong[batDau..ket]);
        }

        // Chuỗi Unicode của BIFF8: độ dài 1 hoặc 2 byte, 1 byte cờ (bit 0: 2 byte/ký tự; bit 2,3: phần phụ cần bỏ qua).
        private static string DocChuoiUnicode(byte[] d, ref int p, bool doDai2Byte)
        {
            if (p + (doDai2Byte ? 3 : 2) > d.Length) return "";
            int soKyTu = doDai2Byte ? BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(p)) : d[p];
            p += doDai2Byte ? 2 : 1;
            var co = d[p++];
            if ((co & 0x08) != 0) p += 2;
            if ((co & 0x04) != 0) p += 4;
            var hai = (co & 0x01) != 0;
            var soByte = Math.Min(soKyTu * (hai ? 2 : 1), Math.Max(0, d.Length - p));
            var chu = hai ? Encoding.Unicode.GetString(d, p, soByte - soByte % 2) : Encoding.Latin1.GetString(d, p, soByte);
            p += soByte;
            return chu;
        }

        private static ushort U16(byte[] d, int o) => BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(o));
    }

    // Đọc nối các đoạn SST + CONTINUE: khi chữ bị cắt sang đoạn mới, byte đầu đoạn mới là cờ độ rộng ký tự.
    private sealed class DocNoiTiep(List<byte[]> doan)
    {
        private int _doan, _p;
        public bool Het => _doan >= doan.Count;

        private void SangDoanMoi() { while (_doan < doan.Count && _p >= doan[_doan].Length) { _doan++; _p = 0; } }

        public byte Byte() { SangDoanMoi(); if (Het) return 0; return doan[_doan][_p++]; }
        public ushort U16() => (ushort)(Byte() | (Byte() << 8));
        public uint U32() => (uint)(U16() | (U16() << 16));

        public void BoQua(int soByte)
        {
            while (soByte > 0 && !Het)
            {
                SangDoanMoi(); if (Het) return;
                var con = doan[_doan].Length - _p;
                var buoc = Math.Min(con, soByte);
                _p += buoc; soByte -= buoc;
            }
        }

        public string KyTu(int soKyTu, bool haiByte)
        {
            var sb = new StringBuilder(soKyTu);
            while (soKyTu > 0 && !Het)
            {
                if (_p >= doan[_doan].Length)
                {
                    _doan++; _p = 0;
                    if (Het) break;
                    haiByte = (doan[_doan][_p++] & 0x01) != 0;
                    continue;
                }
                var d = doan[_doan];
                if (haiByte)
                {
                    if (_p + 1 >= d.Length) { _p = d.Length; continue; }
                    sb.Append((char)(d[_p] | (d[_p + 1] << 8))); _p += 2;
                }
                else sb.Append((char)d[_p++]);
                soKyTu--;
            }
            return sb.ToString();
        }
    }
}
