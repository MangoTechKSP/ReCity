using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using ReCity;

static class Program
{
    static int checks;
    static void Check(bool condition,string why)
    {
        ++checks;
        if(!condition)
        {
            Console.Error.WriteLine("FAILED "+why);
            throw new Exception(why);
        }
    }
    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");
        var random=new Random(8);
        for(int i=0;i<3000;i++)
        {
            bool lat=i%2==0;
            double n=(random.NextDouble()-.5)*(lat?180:360);
            foreach(bool dms in new[]{false,true})
            {
                string s=Coordinates.Format(n,lat,dms);
                Check(Coordinates.Parse(s,lat,dms,out var back) && Math.Abs(back-n)<.00000015,s);
            }
        }
        foreach(var s in new[]{"31° 14′ 08.34″ N","北纬31度14分08.34秒","31:14:8.34","31 14 08,34"})
            Check(Coordinates.Parse(s,true,true,out var n) && Math.Abs(n-31.23565)<1e-8,s);
        Check(Coordinates.Parse("0° 3′ 00″ W",false,true,out var west) && west==-.05,"negative zero");
        Check(Coordinates.Parse("−121,501254",false,false,out var lon) && lon==-121.501254,"decimal");
        foreach(string s in new[]{"90 0 1","0 60 1","31 0 60","0 0 0 W","3 -2 0","-1 0 0 N","NaN","1",""})
            Check(!Coordinates.Parse(s,true,true,out _),s);
        foreach(string s in new[]{"90.0001","NaN","Infinity","3e2","-2S","+"})
            Check(!Coordinates.Parse(s,true,false,out _),s);
        Check(Coordinates.Distance(0,179.9999,0,-179.9999,6371010)<23,"antimeridian");
        Check(Math.Abs(Coordinates.Distance(31.23565,121.501254,31.235607482,121.501264111,6371010)-4.8245)<.001,"Shanghai neighbours");
        var book=PlaceBook.Offline.Value.Result;
        var hits=new List<Place>();
        var cities=book.All.Take(16).ToList();
        foreach(var city in cities)
        {
            int count=book.All.Count(p=>p.City==city);
            Check(count>=50 && count<=100,city.Name+" "+count);
            foreach(var tag in "en zh-cn zh-tw ja ko ru de es pt it pl fr ar".Split(' '))
            {
                string text=city.Display(tag);
                book.Search(text,hits);
                Check(hits.Contains(city) && hits.Count(p=>p.City==city)==count,text);
            }
        }
        foreach(string text in new[]{"纽约","紐約","ニューヨーク","New York","NYC","Нью-Йорк","뉴욕"})
        {
            book.Search(text,hits);
            Check(hits.Count>50 && hits[0].Name=="New York",text);
        }
        foreach(string text in new[]{"上海 金茂","Tokyo Tower","Burj Khalifa","胡夫金字塔","帝国大厦","Eiffel Tower","東京","موسكو","Sao Paulo","Istanbul"})
        {
            book.Search(text,hits);Check(hits.Count>0,text);
        }
        void Landmark(string name,double latitude,double longitude,params string[] aliases)
        {
            var place=book.All.Single(p=>p.Name==name);
            Check(place.Region=="US" && Math.Abs(place.Lat-latitude)<1e-8 && Math.Abs(place.Lon-longitude)<1e-8,name+" coordinates");
            foreach(string text in aliases)
            {
                book.Search(text,hits);
                Check(hits.Count>0 && hits[0]==place,name+" first for "+text);
            }
        }
        Landmark("The Pentagon",38.871000,-77.055962,"Pentagon","The Pentagon","五角大楼","五角大樓","五角大廈",
                 "五角大厦","华盛顿五角大楼","Arlington Pentagon","ペンタゴン","Пентагон","펜타곤",
                 "البنتاغون","El Pentagono","Pentagone","Il Pentagono","O Pentágono","Lầu Năm Góc");
        Landmark("Empire State Building",40.74844,-73.98566,"Empire State Building","ESB","帝国大厦","帝國大廈",
                 "纽约 帝国大厦","NYC ESB","エンパイア・ステート・ビルディング","뉴욕 엠파이어");
        book.Search("",hits);
        Check(hits.Count==854+1163,"offline catalog size");
        using(var data=typeof(PlaceBook).Assembly.GetManifestResourceStream("ReCity.Places.gz"))
            Console.WriteLine("PASS {0} checks, {1} places, {2} bytes",checks,hits.Count,data.Length);
    }
}
