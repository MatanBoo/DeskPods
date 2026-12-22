using System;

public class MyDay
{
    public string id { get; set; }
    public string name { get; set; }
    public int day { get; set; }
    public int month { get; set; }
    public int year { get; set; }      // only used when yearly is false
    public bool yearly { get; set; }
    public MyDay() { id = ""; name = ""; yearly = true; }
    public MyDay Copy() { return (MyDay)MemberwiseClone(); }
}

