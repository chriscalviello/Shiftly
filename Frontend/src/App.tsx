import {
  createBrowserRouter,
  Navigate,
  RouterProvider,
} from "react-router-dom";

import { AuthProvider, useAuth } from "@/contexts/auth-context";
import { GuestRoute, ProtectedRoute } from "@/components/auth/protected-route";

import { AppLayout } from "@/layouts/app-layout";
import { OrganizationsPage } from "@/pages/organizations-page";
import { DepartmentsPage } from "@/pages/departments-page";
import { TeamPage } from "@/pages/team-page";
import { SchedulePage } from "@/pages/schedule-page";
import { LoginPage } from "@/pages/login-page";
import { RegisterPage } from "@/pages/register-page";

function HomeRoute() {
  const { user } = useAuth();

  return user?.isAdmin ? (
    <OrganizationsPage />
  ) : (
    <Navigate to="/schedule" replace />
  );
}

const router = createBrowserRouter([
  {
    path: "/login",
    element: (
      <GuestRoute>
        <LoginPage />
      </GuestRoute>
    ),
  },
  {
    path: "/register",
    element: (
      <GuestRoute>
        <RegisterPage />
      </GuestRoute>
    ),
  },
  {
    element: (
      <ProtectedRoute>
        <AppLayout />
      </ProtectedRoute>
    ),
    children: [
      { index: true, element: <HomeRoute /> },
      { path: "departments", element: <DepartmentsPage /> },
      { path: "team", element: <TeamPage /> },
      { path: "schedule", element: <SchedulePage /> },
    ],
  },
  {
    path: "*",
    element: <Navigate to="/" replace />,
  },
]);

function App() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  );
}

export default App;
