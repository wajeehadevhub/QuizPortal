using System.Data.SQLite;
using System.IO;
using System.Windows.Forms;
namespace QuizPortal.Data{  
    public static class Db
    {
        static string path = Path.Combine(Application.StartupPath, "quiz.db");
        public static SQLiteConnection Get()
            => new SQLiteConnection("Data Source=" + path + ";Version=3;");
        public static void Init()
        {
            using (var con = Get())
            {
                con.Open();
                string sql = @"
CREATE TABLE IF NOT EXISTS Users (Id INTEGER PRIMARY KEY AUTOINCREMENT,FullName TEXT, Username TEXT UNIQUE,
Password TEXT, Role TEXT);

CREATE TABLE IF NOT EXISTS Questions (Id INTEGER PRIMARY KEY AUTOINCREMENT,QuestionText TEXT, OptionA TEXT, OptionB 
TEXT,OptionC TEXT, OptionD TEXT, CorrectOption TEXT);
CREATE TABLE IF NOT EXISTS Results (Id INTEGER PRIMARY KEY AUTOINCREMENT,UserId INTEGER, Username TEXT,Score INTEGER,
Total INTEGER, TakenOn TEXT);
INSERT OR IGNORE INTO Users (FullName,Username,Password,Role)
VALUES ('Admin','admin','240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9','Admin');";
                new SQLiteCommand(sql, con).ExecuteNonQuery();
            }
        }}}