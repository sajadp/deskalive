static class Worlds {
 public static readonly int[] Pals={13,14,15,17};
 public static readonly string[] PalsEn={"Bear","Capybara","Chick","Coffee cat"};
 public static readonly string[] PalsFa={"خرس","کاپیبارا","جوجه","گربهٔ قهوه‌خور"};
 public static bool Cast(int id){return id==13||id==14||id==15||id==17;}
 public static int Tile(int id){return id==20?0:Cast(id)?1:System.Array.IndexOf(Ids,id);}
 // Retired scenes keep their old numeric IDs. Never renumber saved themes.
 public static int Migrate(int id){return id==22?0:id;}
 public static readonly int[] Ids={10,13,11,16,0,21,23,24,25,9};
 public static readonly string[] Fa={"میلو و میرو","رفقای میز","شیشهٔ زلال","فانوس قطبی","تالاب شب‌تاب","باغ شب‌تاب","پیشی و کاموا","فرش ایرانی","شفق شمالی","خلیج فارس"};
 public static readonly string[] En={"Milo & Miro","Desk Pals","Liquid Glass","Polar Light","Glow Lagoon","Firefly Garden","Kitten & Yarn","Persian Rug","Northern Lights","Persian Gulf"};
}
