using ServiceLib.Manager;
using ServiceLib.Models.Entities;
static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
var db=SQLiteHelper.Instance;
var today=new DateTime(2026,12,2);
db.Rows[today.Ticks]=new(){Day=today.Ticks,Down=100,Up=10};
db.Rows[today.AddDays(-1).Ticks]=new(){Day=today.AddDays(-1).Ticks,Down=200,Up=20};
db.Rows[today.AddDays(-2).Ticks]=new(){Day=today.AddDays(-2).Ticks,Down=300,Up=30};
db.Rows[today.AddDays(-8).Ticks]=new(){Day=today.AddDays(-8).Ticks,Down=400,Up=40};
var m=new DailyTrafficManager();await m.Init();
Check(m.SnapshotAt(0,today).Down==100,"day");
Check(m.SnapshotAt(1,today).Down==600,"Monday week boundary");
Check(m.SnapshotAt(2,today).Down==300,"month boundary");
await m.Clear();Check(m.Snapshot(0).Down==0,"clear");
await Task.WhenAll(Enumerable.Range(0,100).Select(_=>m.Record(5,2)));
await m.Record(-50,-10);await m.Flush();await m.Flush();
Check(m.Snapshot(0).Down==500 && m.Snapshot(0).Up==200,"concurrent accumulation and negative delta");
var restored=new DailyTrafficManager();await restored.Init();
Check(restored.Snapshot(0).Down==500 && db.Rows.Count==1,"idempotent flush and reload");
