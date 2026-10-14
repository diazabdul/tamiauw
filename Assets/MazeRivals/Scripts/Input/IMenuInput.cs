// Input navigasi UI. Semua nilai bersifat "terjadi di frame ini" (edge), bukan ditahan.
public interface IMenuInput
{
    int HorizontalStep { get; }   // -1 kiri, 0, 1 kanan
    int VerticalStep { get; }     // -1 bawah, 0, 1 atas
    bool ConfirmPressed { get; }
    bool BackPressed { get; }
}
