namespace BhytFileProcessorService.Services
{
    public interface IMasterDataCacheService
    {
        bool IsMaTinhHopLe(string maTinh);
        bool IsMaHuyenHopLe(string maTinh, string maHuyen);
    }
}