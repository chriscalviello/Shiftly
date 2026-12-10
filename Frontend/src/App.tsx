import { Navigate, Route, Routes } from "react-router-dom";

import { AppLayout } from "@/layouts/app-layout";
import { OrganizationsPage } from "@/pages/organizations-page";
import { DepartmentsPage } from "@/pages/departments-page";

function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<OrganizationsPage />} />
        <Route path="departments" element={<DepartmentsPage />} />
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export default App;
