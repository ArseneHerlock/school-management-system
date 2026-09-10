import sqlite3
import os

db_path = os.path.expandvars(r"%APPDATA%\pgadmin\pgadmin4.db")
try:
    conn = sqlite3.connect(db_path)
    cursor = conn.cursor()
    cursor.execute("SELECT name, host, port, username FROM server")
    for row in cursor.fetchall():
        print(f"Server Name: {row[0]}")
        print(f"  Host: {row[1]}")
        print(f"  Port: {row[2]}")
        print(f"  User: {row[3]}")
        print("-" * 20)
    conn.close()
except Exception as e:
    print("Error reading pgAdmin DB:", e)
