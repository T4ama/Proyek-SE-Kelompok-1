using UnityEngine;

// Kategori halangan berdasarkan tata ruang pada kedua pengendali.
public static class AturanBenturan
{
    public static bool Dihitung(ControllerColliderHit hit)
    {
        if (hit.normal.y > 0.65f) return false;
        var objek = hit.gameObject;
        return objek.tag is "Wall" or "Desk" or "Debris" ||
               objek.name == "Meja_Papan" ||
               objek.transform.parent?.name is "Walls_Dalam" or "Walls_Luar" or "Tumpukan";
    }
}
