import { useEffect, useState } from "react";
import { MoreHorizontal, Plus } from "lucide-react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { organizationService } from "@/services/organization-service";
import type { Organization } from "@/types/organization";

export function OrganizationsPage() {
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [isCreateDialogOpen, setIsCreateDialogOpen] = useState(false);
  const [organizationName, setOrganizationName] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  useEffect(() => {
    async function loadOrganizations() {
      try {
        const result = await organizationService.getAll();
        setOrganizations(result.items);
      } catch {
        setError("Unable to load organizations. Please try again.");
      } finally {
        setIsLoading(false);
      }
    }

    loadOrganizations();
  }, []);

  async function handleCreateOrganization() {
    const name = organizationName.trim();

    if (!name) {
      setFormError("Organization name is required.");
      return;
    }

    setIsSaving(true);
    setFormError(null);

    try {
      await organizationService.create({ name });

      const result = await organizationService.getAll();
      setOrganizations(result.items);

      setOrganizationName("");
      setIsCreateDialogOpen(false);
    } catch {
      setFormError("Unable to create organization. Please try again.");
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <div className="space-y-8 p-8">
      {/* Page header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">
            Organizations
          </h1>
          <p className="mt-1 text-sm text-muted-foreground">
            Manage the organizations using your Shiftly workspace.
          </p>
        </div>

        <Button
          onClick={() => {
            setFormError(null);
            setOrganizationName("");
            setIsCreateDialogOpen(true);
          }}
        >
          <Plus className="mr-2 size-4" />
          Add organization
        </Button>
      </div>

      {/* Organizations table */}
      <div className="rounded-xl border bg-card">
        {isLoading ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Loading organizations...
          </div>
        ) : error ? (
          <div className="p-8 text-center text-sm text-destructive">
            {error}
          </div>
        ) : organizations.length === 0 ? (
          <div className="p-8 text-center">
            <h2 className="font-semibold">No organizations yet</h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Create your first organization to get started.
            </p>
          </div>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Organization name</TableHead>
                <TableHead className="w-16 text-right">Actions</TableHead>
              </TableRow>
            </TableHeader>

            <TableBody>
              {organizations.map((organization) => (
                <TableRow key={organization.identifier}>
                  <TableCell className="font-medium">
                    {organization.name}
                  </TableCell>
                  <TableCell className="text-right">
                    <Button variant="ghost" size="icon">
                      <MoreHorizontal className="size-4" />
                      <span className="sr-only">
                        Actions for {organization.name}
                      </span>
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </div>

      <Dialog open={isCreateDialogOpen} onOpenChange={setIsCreateDialogOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Add organization</DialogTitle>
            <DialogDescription>
              Enter the name of the organization you want to add to Shiftly.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-2 py-4">
            <label htmlFor="organization-name" className="text-sm font-medium">
              Organization name
            </label>
            <Input
              id="organization-name"
              placeholder="e.g. Rosewood Amsterdam"
              value={organizationName}
              onChange={(event) => {
                setOrganizationName(event.target.value);
                setFormError(null);
              }}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();
                  handleCreateOrganization();
                }
              }}
            />
            {formError && (
              <p className="text-sm text-destructive">{formError}</p>
            )}
          </div>

          <DialogFooter>
            <Button
              variant="outline"
              onClick={() => setIsCreateDialogOpen(false)}
              disabled={isSaving}
            >
              Cancel
            </Button>
            <Button onClick={handleCreateOrganization} disabled={isSaving}>
              {isSaving ? "Creating..." : "Create organization"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
