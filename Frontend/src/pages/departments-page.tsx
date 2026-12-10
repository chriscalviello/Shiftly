import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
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
import { departmentService } from "@/services/department-service";
import type { Organization } from "@/types/organization";
import type { Department } from "@/types/department";

export function DepartmentsPage() {
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [selectedOrganizationId, setSelectedOrganizationId] = useState("");

  const [departments, setDepartments] = useState<Department[]>([]);
  const [isLoadingOrganizations, setIsLoadingOrganizations] = useState(true);
  const [isLoadingDepartments, setIsLoadingDepartments] = useState(false);

  const [error, setError] = useState<string | null>(null);

  // Create and edit state
  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const [editingDepartment, setEditingDepartment] = useState<Department | null>(
    null,
  );
  const [departmentName, setDepartmentName] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  // Delete state
  const [deletingDepartment, setDeletingDepartment] =
    useState<Department | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  // Load all organizations for the selector
  useEffect(() => {
    async function loadOrganizations() {
      try {
        const pageSize = 100;
        let page = 1;
        let hasNextPage = true;
        const allOrganizations: Organization[] = [];

        while (hasNextPage) {
          const result = await organizationService.getAll(page, pageSize);

          allOrganizations.push(...result.items);
          hasNextPage = result.hasNextPage;
          page++;
        }

        setOrganizations(allOrganizations);

        if (allOrganizations.length > 0) {
          setSelectedOrganizationId(allOrganizations[0].identifier);
        }
      } catch {
        setError("Unable to load organizations. Please try again.");
      } finally {
        setIsLoadingOrganizations(false);
      }
    }

    loadOrganizations();
  }, []);

  // Load departments whenever the selected organization changes
  useEffect(() => {
    if (!selectedOrganizationId) {
      setDepartments([]);
      return;
    }

    let isActive = true;

    async function loadDepartments() {
      setIsLoadingDepartments(true);
      setError(null);

      try {
        const result = await departmentService.getAll(selectedOrganizationId);

        if (isActive) {
          setDepartments(result);
        }
      } catch {
        if (isActive) {
          setError("Unable to load departments. Please try again.");
        }
      } finally {
        if (isActive) {
          setIsLoadingDepartments(false);
        }
      }
    }

    loadDepartments();

    return () => {
      isActive = false;
    };
  }, [selectedOrganizationId]);

  async function refreshDepartments() {
    if (!selectedOrganizationId) return;

    const result = await departmentService.getAll(selectedOrganizationId);
    setDepartments(result);
  }

  function openCreateDialog() {
    setEditingDepartment(null);
    setDepartmentName("");
    setFormError(null);
    setIsDialogOpen(true);
  }

  function openEditDialog(department: Department) {
    setEditingDepartment(department);
    setDepartmentName(department.name);
    setFormError(null);
    setIsDialogOpen(true);
  }

  async function handleSaveDepartment() {
    if (!selectedOrganizationId) return;

    const name = departmentName.trim();

    if (!name) {
      setFormError("Department name is required.");
      return;
    }

    setIsSaving(true);
    setFormError(null);

    try {
      if (editingDepartment) {
        await departmentService.update(
          selectedOrganizationId,
          editingDepartment.identifier,
          { name },
        );
      } else {
        await departmentService.create(selectedOrganizationId, { name });
      }

      await refreshDepartments();

      setIsDialogOpen(false);
      setEditingDepartment(null);
      setDepartmentName("");
    } catch {
      setFormError(
        editingDepartment
          ? "Unable to update department. Please try again."
          : "Unable to create department. Please try again.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  async function handleDeleteDepartment() {
    if (!selectedOrganizationId || !deletingDepartment) return;

    setIsDeleting(true);
    setDeleteError(null);

    try {
      await departmentService.delete(
        selectedOrganizationId,
        deletingDepartment.identifier,
      );

      await refreshDepartments();
      setDeletingDepartment(null);
    } catch {
      setDeleteError("Unable to delete department. Please try again.");
    } finally {
      setIsDeleting(false);
    }
  }

  const selectedOrganization = organizations.find(
    (organization) => organization.identifier === selectedOrganizationId,
  );

  return (
    <div className="space-y-8 p-8">
      {/* Page header */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Departments</h1>
          <p className="mt-1 text-sm text-muted-foreground">
            Organize your team into departments.
          </p>
        </div>

        <Button
          className="cursor-pointer"
          onClick={openCreateDialog}
          disabled={!selectedOrganizationId}
        >
          <Plus className="mr-2 size-4" />
          Add department
        </Button>
      </div>

      {/* Organization selector */}
      <div className="max-w-sm space-y-2">
        <label htmlFor="organization-selector" className="text-sm font-medium">
          Organization
        </label>

        <select
          id="organization-selector"
          value={selectedOrganizationId}
          onChange={(event) => setSelectedOrganizationId(event.target.value)}
          disabled={isLoadingOrganizations || organizations.length === 0}
          className="flex h-10 w-full cursor-pointer rounded-md border border-input bg-background px-3 py-2 text-sm shadow-xs outline-none transition-colors focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50"
        >
          {organizations.map((organization) => (
            <option
              key={organization.identifier}
              value={organization.identifier}
            >
              {organization.name}
            </option>
          ))}
        </select>
      </div>

      {/* Departments table */}
      <div className="rounded-xl border bg-card">
        {isLoadingOrganizations ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Loading organizations...
          </div>
        ) : organizations.length === 0 ? (
          <div className="p-8 text-center">
            <h2 className="font-semibold">No organizations found</h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Create an organization before adding departments.
            </p>
            <Button asChild className="mt-4 cursor-pointer">
              <Link to="/">Go to organizations</Link>
            </Button>
          </div>
        ) : isLoadingDepartments ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Loading departments...
          </div>
        ) : error ? (
          <div className="p-8 text-center text-sm text-destructive">
            {error}
          </div>
        ) : departments.length === 0 ? (
          <div className="p-8 text-center">
            <h2 className="font-semibold">No departments yet</h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Add the first department to {selectedOrganization?.name}.
            </p>
            <Button className="mt-4 cursor-pointer" onClick={openCreateDialog}>
              <Plus className="mr-2 size-4" />
              Add department
            </Button>
          </div>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Department name</TableHead>
                <TableHead className="w-24 text-right">Actions</TableHead>
              </TableRow>
            </TableHeader>

            <TableBody>
              {departments.map((department) => (
                <TableRow key={department.identifier}>
                  <TableCell className="font-medium">
                    {department.name}
                  </TableCell>

                  <TableCell>
                    <div className="flex items-center justify-end gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        className="cursor-pointer text-muted-foreground transition-colors hover:bg-primary/10 hover:text-primary"
                        aria-label={`Edit ${department.name}`}
                        title="Edit department"
                        onClick={() => openEditDialog(department)}
                      >
                        <Pencil className="size-4" />
                      </Button>

                      <Button
                        variant="ghost"
                        size="icon"
                        className="cursor-pointer text-muted-foreground transition-colors hover:bg-destructive/10 hover:text-destructive"
                        aria-label={`Delete ${department.name}`}
                        title="Delete department"
                        onClick={() => {
                          setDeletingDepartment(department);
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
        open={isDialogOpen}
        onOpenChange={(open) => {
          if (isSaving) return;

          setIsDialogOpen(open);

          if (!open) {
            setEditingDepartment(null);
            setDepartmentName("");
            setFormError(null);
          }
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>
              {editingDepartment ? "Edit department" : "Add department"}
            </DialogTitle>
            <DialogDescription>
              {editingDepartment
                ? "Update the department name."
                : `Add a department to ${selectedOrganization?.name ?? "this organization"}.`}
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-2 py-4">
            <label htmlFor="department-name" className="text-sm font-medium">
              Department name
            </label>

            <Input
              id="department-name"
              placeholder="e.g. Housekeeping"
              value={departmentName}
              onChange={(event) => {
                setDepartmentName(event.target.value);
                setFormError(null);
              }}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();
                  handleSaveDepartment();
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
              onClick={() => setIsDialogOpen(false)}
              disabled={isSaving}
            >
              Cancel
            </Button>

            <Button
              className="cursor-pointer"
              onClick={handleSaveDepartment}
              disabled={isSaving}
            >
              {isSaving
                ? "Saving..."
                : editingDepartment
                  ? "Save changes"
                  : "Create department"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Delete confirmation */}
      <AlertDialog
        open={!!deletingDepartment}
        onOpenChange={(open) => {
          if (!open && !isDeleting) {
            setDeletingDepartment(null);
            setDeleteError(null);
          }
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Delete department?</AlertDialogTitle>
            <AlertDialogDescription>
              Are you sure you want to delete{" "}
              <strong>{deletingDepartment?.name}</strong>? This action cannot be
              undone.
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
              onClick={handleDeleteDepartment}
              disabled={isDeleting}
            >
              {isDeleting ? "Deleting..." : "Delete department"}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
