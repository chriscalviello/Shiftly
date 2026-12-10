import { Button } from "@/components/ui/button";

export function DashboardPage() {
  return (
    <div className="space-y-8 p-8">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Overview</h1>
        <p className="mt-1 text-sm text-muted-foreground">
          Welcome to Shiftly. Here's an overview of your workspace.
        </p>
      </div>

      <div className="rounded-xl border bg-card p-8">
        <h2 className="text-lg font-semibold">Welcome to Shiftly</h2>

        <p className="mt-2 max-w-xl text-sm text-muted-foreground">
          Your workspace is ready. Start by setting up your organization and
          adding your departments and team members.
        </p>

        <div className="mt-6">
          <Button>Set up your organization</Button>
        </div>
      </div>
    </div>
  );
}
