package storage

import (
	"database/sql"
	"log"

	_ "github.com/go-sql-driver/mysql"
)

func NewMySQL(dsn string) *sql.DB {
	db, err := sql.Open("mysql", dsn)
	if err != nil {
		log.Fatalf("storage: mysql open: %v", err)
	}
	if err = db.Ping(); err != nil {
		log.Fatalf("storage: mysql ping: %v", err)
	}
	db.SetMaxOpenConns(25)
	db.SetMaxIdleConns(10)
	log.Println("storage: mysql connected")
	return db
}
