# Gatherly frontend

Gatherly is the React client for the Event Management System API. It supports:

- Public event discovery and event detail pages.
- Attendee registration, sign-in, ticket reservations, and profile updates.
- Organizer event publishing and ticket-tier management.
- Permission-gated category, registration, user-role, and role/permission administration.

## Run locally

Requirements: Node.js and the backend API running at `http://localhost:5330`.

```powershell
npm install
npm run dev
```

The API base URL defaults to `http://localhost:5330/api`. To use another API host, provide `VITE_API_BASE_URL` in the Vite environment, including the `/api` path.

The backend CORS policy currently permits the Vite origin `http://localhost:5173`.

## Validate and build

```powershell
npm run build
npm run lint
npm run preview
```

Successful API responses use the `ApiResponse<T>` envelope. The frontend services unwrap `data`; validation and server errors retain the backend `ApiError` response.
