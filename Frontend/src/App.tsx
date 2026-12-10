import { Navigate, Route, Routes } from "react-router-dom";

import { AppLayout } from "@/layouts/app-layout";
import { OrganizationsPage } from "@/pages/organizations-page";
import { DepartmentsPage } from "@/pages/departments-page";
import { TeamPage } from "@/pages/team-page";
import { SchedulePage } from "@/pages/schedule-page";

function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<OrganizationsPage />} />
        <Route path="departments" element={<DepartmentsPage />} />
        <Route path="team" element={<TeamPage />} />
        <Route path="schedule" element={<SchedulePage />} />
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export default App;
