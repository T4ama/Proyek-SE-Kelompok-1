using UnityEngine;
using UnityEditor;

// =====================================================================
// BuatKarakter  (Editor script, hanya jalan di Unity Editor)
// Merakit Tubuh_Pemain: badan, 2 lengan, 2 kaki (tanpa kepala, karena
// kepala pemain = kamera). Tinggi total 1.7 m (1 unit = 1 meter).
// Lengan & kaki digantung pada "Sendi" di bahu/pinggul
// = PIVOT YANG DIPINDAH (pedoman 4.1), supaya berayun dari pangkalnya.
// Cara pakai: menu atas  Proyek SE > Buat Tubuh Pemain
// =====================================================================
public static class BuatKarakter
{
    const string FolderMaterial = "Assets/_Project/Karakter/Materials";

    [MenuItem("Proyek SE/Buat Tubuh Pemain")]
    static void Buat()
    {
        // 1) Warna
        var bajuMat   = BuatMaterial("Mat_Baju",   "#00A99D");  // toska, warna kelompok
        var kulitMat  = BuatMaterial("Mat_Kulit",  "#E0B48C");
        var celanaMat = BuatMaterial("Mat_Celana", "#2C3E50");

        // 2) Induk, titik (0,0,0) = telapak kaki
        var tubuh = new GameObject("Tubuh_Pemain");

        // 3) Badan: dari 0.8 m sampai 1.4 m
        Bagian(PrimitiveType.Cube, "Badan", tubuh.transform,
               new Vector3(0, 1.1f, 0), new Vector3(0.4f, 0.6f, 0.2f), bajuMat);

        // 4) Sendi = pivot dipindah ke bahu & pinggul
        var bahuKi = Sendi("Sendi_BahuKiri",     tubuh.transform, new Vector3(-0.26f, 1.38f, 0));
        var bahuKa = Sendi("Sendi_BahuKanan",    tubuh.transform, new Vector3( 0.26f, 1.38f, 0));
        var pingKi = Sendi("Sendi_PinggulKiri",  tubuh.transform, new Vector3(-0.1f,  0.8f,  0));
        var pingKa = Sendi("Sendi_PinggulKanan", tubuh.transform, new Vector3( 0.1f,  0.8f,  0));

        // 5) Lengan (55 cm) & kaki (80 cm) menggantung dari sendinya
        Bagian(PrimitiveType.Cube, "Lengan", bahuKi, new Vector3(0, -0.28f, 0), new Vector3(0.1f, 0.55f, 0.1f),  kulitMat);
        Bagian(PrimitiveType.Cube, "Lengan", bahuKa, new Vector3(0, -0.28f, 0), new Vector3(0.1f, 0.55f, 0.1f),  kulitMat);
        Bagian(PrimitiveType.Cube, "Kaki",   pingKi, new Vector3(0, -0.4f, 0),  new Vector3(0.15f, 0.8f, 0.15f), celanaMat);
        Bagian(PrimitiveType.Cube, "Kaki",   pingKa, new Vector3(0, -0.4f, 0),  new Vector3(0.15f, 0.8f, 0.15f), celanaMat);

        // 6) Bisa Ctrl+Z dan langsung terpilih
        Undo.RegisterCreatedObjectUndo(tubuh, "Buat Tubuh Pemain");
        Selection.activeGameObject = tubuh;
    }

    // Objek kosong sebagai sendi (pivot)
    static Transform Sendi(string nama, Transform induk, Vector3 pos)
    {
        var s = new GameObject(nama).transform;
        s.SetParent(induk, false);
        s.localPosition = pos;
        return s;
    }

    // Satu bagian tubuh dari bentuk dasar
    static void Bagian(PrimitiveType tipe, string nama, Transform induk, Vector3 pos, Vector3 skala, Material mat)
    {
        var g = GameObject.CreatePrimitive(tipe);
        g.name = nama;
        g.transform.SetParent(induk, false);
        g.transform.localPosition = pos;
        g.transform.localScale = skala;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(g.GetComponent<Collider>());   // tabrakan diurus CharacterController
    }

    // Material berwarna (dibuat sekali, dipakai ulang)
    static Material BuatMaterial(string nama, string hex)
    {
        string path = FolderMaterial + "/" + nama + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader);
        ColorUtility.TryParseHtmlString(hex, out var warna);
        mat.color = warna;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}