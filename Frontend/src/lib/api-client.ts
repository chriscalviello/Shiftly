const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "";

interface RequestOptions extends RequestInit {}

export class ApiError extends Error {
  public status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

export async function apiRequest<T>(
  endpoint: string,
  options: RequestOptions = {},
): Promise<T> {
  const apiEndpoint =
    endpoint === "/api" || endpoint.startsWith("/api/")
      ? endpoint
      : `/api${endpoint.startsWith("/") ? endpoint : `/${endpoint}`}`;

  const response = await fetch(`${API_BASE_URL}${apiEndpoint}`, {
    ...options,
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      ...options.headers,
    },
  });

  const responseText = await response.text();

  if (!response.ok) {
    let message = `API request failed: ${response.status}`;

    if (responseText) {
      try {
        const body = JSON.parse(responseText);

        if (Array.isArray(body.errors)) {
          message = body.errors.join(" ");
        } else if (typeof body === "string") {
          message = body;
        } else if (typeof body.title === "string") {
          message = body.title;
        }
      } catch {
        message = responseText;
      }
    }

    throw new ApiError(response.status, message);
  }

  if (!responseText) {
    return undefined as T;
  }

  return JSON.parse(responseText) as T;
}
