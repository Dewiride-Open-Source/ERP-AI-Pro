import { nextConfig } from "@dewiride/erp-config/eslint/next";
import { defineConfig, globalIgnores } from "eslint/config";

export default defineConfig([
  ...nextConfig,
  globalIgnores(["app/**", "proxy.ts", "instrumentation*.ts", "api-client/**"]),
]);
