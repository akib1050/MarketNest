import type { NextConfig } from "next";

// The browser only ever talks to this Next.js server; /api is proxied to the ASP.NET Core API.
// That keeps the refresh cookie first-party and removes the need for CORS.
const apiUrl = (process.env.API_URL?.trim() || "http://localhost:5030").replace(/\/+$/, "");

const nextConfig: NextConfig = {
  cacheComponents: true,
  partialPrefetching: true,
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
  async rewrites() {
    return [{ source: "/api/:path*", destination: `${apiUrl}/api/:path*` }];
  },
};

export default nextConfig;
