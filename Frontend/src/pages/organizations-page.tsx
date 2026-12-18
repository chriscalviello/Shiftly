import { useEffect, useState } from "react";
import { Pencil, Plus, Trash2 } from "lucide-react";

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
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";

import { organizationService } from "@/services/organization-service";
import type { Organization } from "@/types/organization";

export function OrganizationsPage() {
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Create and edit state
  const [isCreateDialogOpen, setIsCreateDialogOpen] = useState(false);
  const [editingOrganization, setEditingOrganization] =
    useState<Organization | null>(null);
  const [organizationName, setOrganizationName] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  // Delete state
  const [deletingOrganization, setDeletingOrganization] =
    useState<Organization | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  async function refreshOrganizations() {
    const result = await organizationService.getAll();
    setOrganizations(result.items);
  }

  useEffect(() => {
    async function loadOrganizations() {
      try {
        await refreshOrganizations();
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
      await refreshOrganizations();

      setOrganizationName("");
      setIsCreateDialogOpen(false);
    } catch {
      setFormError("Unable to create organization. Please try again.");
    } finally {
      setIsSaving(false);
    }
  }

  async function handleUpdateOrganization() {
    if (!editingOrganization) return;

    const name = organizationName.trim();

    if (!name) {
      setFormError("Organization name is required.");
      return;
    }

    setIsSaving(true);
    setFormError(null);

    try {
      await organizationService.update(editingOrganization.identifier, {
        name,
      });

      await refreshOrganizations();

      setOrganizationName("");
      setEditingOrganization(null);
      setIsCreateDialogOpen(false);
    } catch {
      setFormError("Unable to update organization. Please try again.");
    } finally {
      setIsSaving(false);
    }
  }

  async function handleDeleteOrganization() {
    if (!deletingOrganization) return;

    setIsDeleting(true);
    setDeleteError(null);

    try {
      await organizationService.delete(deletingOrganization.identifier);
      await refreshOrganizations();

      setDeletingOrganization(null);
    } catch {
      setDeleteError("Unable to delete organization. Please try again.");
    } finally {
      setIsDeleting(false);
    }
  }

  return (
    <div className="flex h-full min-h-0 flex-col gap-6 overflow-hidden p-6 lg:p-8">
      {/* Page header */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">
            Organizations
          </h1>
          <p className="mt-1 text-sm text-muted-foreground">
            Manage the organizations using your Shiftly workspace.
          </p>
        </div>

        <Button
          className="cursor-pointer"
          onClick={() => {
            setEditingOrganization(null);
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
      <div className="min-h-0 flex-1 overflow-auto rounded-xl border bg-card">
        {isLoading ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Loading organizations...
          </div>
        ) : error ? (
          <div className="flex flex-col items-center gap-3 p-8 text-center">
            <p className="text-sm text-destructive">{error}</p>
            <Button
              variant="outline"
              size="sm"
              className="cursor-pointer"
              onClick={async () => {
                setIsLoading(true);
                setError(null);
                try {
                  await refreshOrganizations();
                } catch {
                  setError("Unable to load organizations. Please try again.");
                } finally {
                  setIsLoading(false);
                }
              }}
            >
              Try again
            </Button>
          </div>
        ) : organizations.length === 0 ? (
          <div className="p-8 text-center">
            <h2 className="font-semibold">No organizations yet</h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Create your first organization to get started.
            </p>
            <Button
              className="mt-4 cursor-pointer"
              onClick={() => {
                setEditingOrganization(null);
                setFormError(null);
                setOrganizationName("");
                setIsCreateDialogOpen(true);
              }}
            >
              <Plus className="mr-2 size-4" />
              Add organization
            </Button>
          </div>
        ) : (
          <Table>
            <TableHeader className="sticky top-0 z-10 bg-muted/40">
              <TableRow className="hover:bg-transparent">
                <TableHead>Organization name</TableHead>
                <TableHead className="w-24 text-right">Actions</TableHead>
              </TableRow>
            </TableHeader>

            <TableBody>
              {organizations.map((organization) => (
                <TableRow
                  key={organization.identifier}
                  className="transition-colors hover:bg-muted/30"
                >
                  <TableCell className="font-medium break-words">
                    {organization.name}
                  </TableCell>

                  <TableCell>
                    <div className="flex items-center justify-end gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        className="cursor-pointer text-muted-foreground transition-colors hover:bg-primary/10 hover:text-primary"
                        aria-label={`Edit ${organization.name}`}
                        title="Edit organization"
                        onClick={() => {
                          setEditingOrganization(organization);
                          setOrganizationName(organization.name);
                          setFormError(null);
                          setIsCreateDialogOpen(true);
                        }}
                      >
                        <Pencil className="size-4" />
                      </Button>

                      <Button
                        variant="ghost"
                        size="icon"
                        className="cursor-pointer text-muted-foreground transition-colors hover:bg-destructive/10 hover:text-destructive"
                        aria-label={`Delete ${organization.name}`}
                        title="Delete organization"
                        onClick={() => {
                          setDeletingOrganization(organization);
                          setDeleteError(null);
                        }}
                      >
                        <Trash2 className="size-4" />
                      </Button>
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </div>

      {/* Create / Edit dialog */}
      <Dialog
        open={isCreateDialogOpen}
        onOpenChange={(open) => {
          if (isSaving) return;

          setIsCreateDialogOpen(open);

          if (!open) {
            setEditingOrganization(null);
            setOrganizationName("");
            setFormError(null);
          }
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>
              {editingOrganization ? "Edit organization" : "Add organization"}
            </DialogTitle>
            <DialogDescription>
              {editingOrganization
                ? "Update the organization's name."
                : "Enter the name of the organization you want to add to Shiftly."}
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-2 py-4">
            <label htmlFor="organization-name" className="text-sm font-medium">
              Organization name
            </label>

            <Input
              id="organization-name"
              placeholder="e.g. Acme Corporation"
              value={organizationName}
              onChange={(event) => {
                setOrganizationName(event.target.value);
                setFormError(null);
              }}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();

                  if (editingOrganization) {
                    handleUpdateOrganization();
                  } else {
                    handleCreateOrganization();
                  }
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
              className="cursor-pointer"
              onClick={() => setIsCreateDialogOpen(false)}
              disabled={isSaving}
            >
              Cancel
            </Button>

            <Button
              className="cursor-pointer"
              onClick={
                editingOrganization
                  ? handleUpdateOrganization
                  : handleCreateOrganization
              }
              disabled={isSaving}
            >
              {isSaving
                ? "Saving..."
                : editingOrganization
                  ? "Save changes"
                  : "Create organization"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Delete confirmation */}
      <AlertDialog
        open={!!deletingOrganization}
        onOpenChange={(open) => {
          if (!open && !isDeleting) {
            setDeletingOrganization(null);
            setDeleteError(null);
          }
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Delete organization?</AlertDialogTitle>
            <AlertDialogDescription>
              Are you sure you want to delete{" "}
              <strong>{deletingOrganization?.name}</strong>? This action cannot
              be undone. All departments belonging to this organization will
              also be deleted.
            </AlertDialogDescription>
          </AlertDialogHeader>

          {deleteError && (
            <p className="text-sm text-destructive">{deleteError}</p>
          )}

          <AlertDialogFooter>
            <AlertDialogCancel className="cursor-pointer" disabled={isDeleting}>
              Cancel
            </AlertDialogCancel>

            <Button
              variant="destructive"
              className="cursor-pointer"
              onClick={handleDeleteOrganization}
              disabled={isDeleting}
            >
              {isDeleting ? "Deleting..." : "Delete organization"}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
