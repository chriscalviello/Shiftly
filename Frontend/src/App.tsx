import {
  createBrowserRouter,
  Navigate,
  RouterProvider,
} from "react-router-dom";

import { AppLayout } from "@/layouts/app-layout";
import { OrganizationsPage } from "@/pages/organizations-page";
import { DepartmentsPage } from "@/pages/departments-page";
import { TeamPage } from "@/pages/team-page";
import { SchedulePage } from "@/pages/schedule-page";

const router = createBrowserRouter([
  {
    element: <AppLayout />,
    children: [
      { index: true, element: <OrganizationsPage /> },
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
  return <RouterProvider router={router} />;
}

export default App;
