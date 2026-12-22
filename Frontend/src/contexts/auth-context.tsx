import {
  createContext,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from "react";

import { apiRequest } from "@/lib/api-client";

export interface AuthUser {
  id: string;
  email: string;
  organizationId: number | null;
  isAdmin: boolean;
}

interface LoginRequest {
  email: string;
  password: string;
}

interface RegisterRequest {
  organizationIdentifier: string;
  email: string;
  password: string;
}

interface RegisterFirstOrganizationRequest {
  organizationName: string;
  email: string;
  password: string;
}

interface AuthContextValue {
  user: AuthUser | null;
  isLoading: boolean;
  login: (request: LoginRequest) => Promise<void>;
  register: (request: RegisterRequest) => Promise<void>;
  registerFirstOrganization: (request: RegisterFirstOrganizationRequest) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  async function loadUser() {
    try {
      const currentUser = await apiRequest<AuthUser>("/api/auth/me");
      setUser(currentUser);
    } catch {
      setUser(null);
    } finally {
      setIsLoading(false);
    }
  }

  useEffect(() => {
    void loadUser();
  }, []);

  async function login(request: LoginRequest) {
    await apiRequest("/api/auth/login", {
      method: "POST",
      body: JSON.stringify(request),
    });

    const currentUser = await apiRequest<AuthUser>("/api/auth/me");
    setUser(currentUser);
  }

  async function register(request: RegisterRequest) {
    await apiRequest("/api/auth/register", {
      method: "POST",
      body: JSON.stringify(request),
    });

    const currentUser = await apiRequest<AuthUser>("/api/auth/me");
    setUser(currentUser);
  }

  async function registerFirstOrganization(request: RegisterFirstOrganizationRequest) {
    await apiRequest("/api/auth/register-first-organization", {
      method: "POST",
      body: JSON.stringify(request),
    });

    const currentUser = await apiRequest<AuthUser>("/api/auth/me");
    setUser(currentUser);
  }

  async function logout() {
    await apiRequest("/api/auth/logout", {
      method: "POST",
    });

    setUser(null);
  }

  return (
    <AuthContext.Provider
      value={{
        user,
        isLoading,
        login,
        register,
        registerFirstOrganization,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used within an AuthProvider.");
  }

  return context;
}
