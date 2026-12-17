import { Building2, CalendarDays, LogOut, Settings, Users } from "lucide-react";
import { NavLink, useNavigate } from "react-router-dom";

import { useAuth } from "@/contexts/auth-context";
import { cn } from "@/lib/utils";

const navigationItems = [
  { label: "Schedule", icon: CalendarDays, href: "/schedule" },
  { label: "Team", icon: Users, href: "/team" },
  { label: "Departments", icon: Building2, href: "/departments" },
];

export function AppSidebar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  async function handleLogout() {
    try {
      await logout();
      navigate("/login", { replace: true });
    } catch {
      // Keep the user signed in if the logout request fails.
    }
  }

  return (
    <aside className="flex h-screen w-64 shrink-0 flex-col border-r bg-white">
      <div className="flex h-16 items-center gap-3 border-b px-6">
        <div className="flex size-9 items-center justify-center rounded-lg bg-primary text-lg font-bold text-primary-foreground">
          S
        </div>

        <span className="text-xl font-semibold tracking-tight">Shiftly</span>
      </div>

      <nav className="flex-1 space-y-1 px-3 py-6">
        <p className="mb-3 px-3 text-xs font-medium uppercase tracking-wider text-muted-foreground">
          Workspace
        </p>

        {user?.isAdmin && (
          <NavLink
            to="/"
            end
            className={({ isActive }) =>
              cn(
                "mb-1 flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium transition-colors",
                isActive
                  ? "bg-accent text-accent-foreground"
                  : "text-muted-foreground hover:bg-muted hover:text-foreground",
              )
            }
          >
            <Building2 className="size-5" />
            Organizations
          </NavLink>
        )}

        {navigationItems.map((item) => {
          const Icon = item.icon;

          return (
            <NavLink
              key={item.label}
              to={item.href}
              className={({ isActive }) =>
                cn(
                  "flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium transition-colors",
                  isActive
                    ? "bg-accent text-accent-foreground"
                    : "text-muted-foreground hover:bg-muted hover:text-foreground",
                )
              }
            >
              <Icon className="size-5" />
              {item.label}
            </NavLink>
          );
        })}
      </nav>

      <div className="border-t p-3">
        <NavLink
          to="/settings"
          className={({ isActive }) =>
            cn(
              "mb-3 flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium transition-colors",
              isActive
                ? "bg-accent text-accent-foreground"
                : "text-muted-foreground hover:bg-muted hover:text-foreground",
            )
          }
        >
          <Settings className="size-5" />
          Settings
        </NavLink>

        <div className="border-t pt-3">
          <p className="truncate px-3 text-sm font-medium">{user?.email}</p>

          {user?.isAdmin && (
            <p className="px-3 pt-1 text-xs text-muted-foreground">
              Platform administrator
            </p>
          )}

          <button
            type="button"
            onClick={handleLogout}
            className="mt-2 flex w-full items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium text-muted-foreground transition-colors hover:bg-muted hover:text-foreground"
          >
            <LogOut className="size-5" />
            Sign out
          </button>
        </div>
      </div>
    </aside>
  );
}
