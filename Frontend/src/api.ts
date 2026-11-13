import axios from "axios";
import { useUser } from "./shared/store/userStore";

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5330/api",
  headers: {
    "Content-Type": "application/json",
  },
});


api.interceptors.request.use(
  (config) => {
    if (typeof window === "undefined") {
      return config;
    }

    const token = localStorage.getItem("token");
    const expiresAt = localStorage.getItem("expiresAt");

    if (expiresAt) {
      const expirationTime = Date.parse(expiresAt);

      // Check if expiration date is valid AND current time has passed it
      if (!isNaN(expirationTime) && Date.now() >= expirationTime) {
        // Clear stored credentials and notify the application.
        localStorage.removeItem("token");
        localStorage.removeItem("expiresAt");
        localStorage.removeItem("permissions");
        useUser.setState({ user: null, permissions: [] });
        window.dispatchEvent(new Event("auth:expired"));
        return Promise.reject(new Error("Token expired. Please log in again."));
      }
    }

    // Attach token if valid
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }

    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401 && localStorage.getItem("token")) {
      localStorage.removeItem("token");
      localStorage.removeItem("expiresAt");
      localStorage.removeItem("permissions");
      useUser.setState({ user: null, permissions: [] });
      window.dispatchEvent(new Event("auth:expired"));
    }

    return Promise.reject(error);
  },
);

export default api;