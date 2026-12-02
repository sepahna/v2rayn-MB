global using ServiceLib.Models.Entities;
global using ServiceLib.Manager;
global using SQLite;
namespace SQLite { public class PrimaryKeyAttribute : Attribute {} }
namespace ServiceLib.Manager {
public static class Logging { public static void SaveLog(string tag, Exception e) => Console.WriteLine(e); }
public class SQLiteHelper {
 public static SQLiteHelper Instance {get;} = new();
 public Dictionary<long,DailyTrafficItem> Rows {get;} = new();
 public SQLiteHelper TableAsync<T>() => this;
 public Task<List<DailyTrafficItem>> ToListAsync()=>Task.FromResult(Rows.Values.Select(x=>new DailyTrafficItem{Day=x.Day,Down=x.Down,Up=x.Up}).ToList());
 public Task<int> ReplaceAsync(DailyTrafficItem row) {Rows[row.Day]=row;return Task.FromResult(1);}
 public Task<int> ExecuteAsync(string sql){Rows.Clear();return Task.FromResult(0);}
}}
