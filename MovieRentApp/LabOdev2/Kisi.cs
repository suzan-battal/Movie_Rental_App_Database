using System;

namespace LabOdev2 {
    public class Kisi {
        public int Id { get; set; }
        public string Ad { get; set; }
        public string Soyad { get; set; }

        public Kisi(string ad, string soyad) {
            Ad = ad;
            Soyad = soyad;
        }
    }
}
