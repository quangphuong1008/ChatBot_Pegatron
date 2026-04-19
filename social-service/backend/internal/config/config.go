package config

import (
	"os"

	"github.com/joho/godotenv"
)

type Config struct {
	Port       string
	MYSQLDSN   string
	RedisAddr  string
	RedisPwd   string
	JWTSecret  string
	CoreAPIURL string
	CORSOrigins string

	// Facebook
	FBAppSecret   string
	FBVerifyToken string

	// Zalo
	ZaloAppSecret   string
	ZaloVerifyToken string

	// AI service
	AIServiceURL    string
	InternalAPIKey  string // key AI service dùng để gọi /internal/*

	// Media
	CloudinaryURL string
}

func Load() *Config {
	_ = godotenv.Load()

	return &Config{
		Port:        getEnv("PORT", "9100"),
		MYSQLDSN:    getEnv("MYSQL_DSN", "root:password@tcp(127.0.0.1:3306)/magentx?parseTime=true&charset=utf8mb4"),
		RedisAddr:   getEnv("REDIS_ADDR", "127.0.0.1:6379"),
		RedisPwd:    getEnv("REDIS_PASSWORD", ""),
		JWTSecret:   getEnv("JWT_SECRET", "social-dev-secret"),
		CoreAPIURL:  getEnv("CORE_API_URL", "http://localhost:2203"),
		CORSOrigins: getEnv("CORS_ORIGINS", "http://localhost:5400"),

		FBAppSecret:   getEnv("FACEBOOK_APP_SECRET", ""),
		FBVerifyToken: getEnv("FACEBOOK_VERIFY_TOKEN", "my-verify-token"),

		ZaloAppSecret:   getEnv("ZALO_APP_SECRET", ""),
		ZaloVerifyToken: getEnv("ZALO_VERIFY_TOKEN", "my-zalo-verify-token"),

		AIServiceURL:   getEnv("AI_SERVICE_URL", "http://localhost:8200"),
		InternalAPIKey: getEnv("INTERNAL_API_KEY", ""),
		CloudinaryURL:  getEnv("CLOUDINARY_URL", ""),
	}
}

func getEnv(key, fallback string) string {
	if v := os.Getenv(key); v != "" {
		return v
	}
	return fallback
}
