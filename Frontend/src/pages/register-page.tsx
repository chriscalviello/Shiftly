import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";

import { useAuth } from "@/contexts/auth-context";
import { ApiError, apiRequest } from "@/lib/api-client";

interface RegistrationStatus {
  requiresInitialSetup: boolean;
}

export function RegisterPage() {
  const { register, registerFirstOrganization } = useAuth();
  const navigate = useNavigate();

  const [requiresInitialSetup, setRequiresInitialSetup] = useState(false);
  const [isCheckingSetup, setIsCheckingSetup] = useState(true);
  const [organizationName, setOrganizationName] = useState("");
  const [organizationIdentifier, setOrganizationIdentifier] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    let isMounted = true;

    apiRequest<RegistrationStatus>("/api/auth/registration-status", { cache: "no-store" })
      .then((status) => {
        if (isMounted) setRequiresInitialSetup(status.requiresInitialSetup);
      })
      .catch(() => {
        if (isMounted) setError("Unable to check registration status. Please refresh the page.");
      })
      .finally(() => {
        if (isMounted) setIsCheckingSetup(false);
      });

    return () => {
      isMounted = false;
    };
  }, []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    setError("");
    setIsSubmitting(true);

    try {
      if (requiresInitialSetup) {
        await registerFirstOrganization({
          organizationName: organizationName.trim(),
          email,
          password,
        });
      } else {
        await register({
          organizationIdentifier: organizationIdentifier.trim(),
          email,
          password,
        });
      }

      navigate("/", { replace: true });
    } catch (submitError) {
      if (submitError instanceof ApiError) {
        setError(submitError.message);
        if (submitError.status === 409) {
          setRequiresInitialSetup(false);
        }
      } else {
        setError("Unable to create your account. Please try again.");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  if (isCheckingSetup) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-background text-sm text-muted-foreground">
        Checking registration...
      </div>
    );
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-background px-4 py-12">
      <div className="w-full max-w-md">
        <div className="mb-8 text-center">
          <div className="mx-auto mb-4 flex size-12 items-center justify-center rounded-xl bg-primary text-xl font-bold text-primary-foreground">
            S
          </div>

          <h1 className="text-2xl font-semibold tracking-tight">
            {requiresInitialSetup ? "Set up your organization" : "Create your account"}
          </h1>

          <p className="mt-2 text-sm text-muted-foreground">
            {requiresInitialSetup
              ? "Create your organization and administrator account to get started."
              : "Join your organization on Shiftly."}
          </p>
        </div>

        <div className="rounded-xl border bg-white p-8 shadow-sm">
          <form onSubmit={handleSubmit} className="space-y-5">
            {requiresInitialSetup ? (
              <div className="space-y-2">
                <label htmlFor="organizationName" className="text-sm font-medium">
                  Organization name
                </label>
                <input
                  id="organizationName"
                  type="text"
                  required
                  maxLength={200}
                  value={organizationName}
                  onChange={(event) => setOrganizationName(event.target.value)}
                  placeholder="Your company"
                  className="h-10 w-full rounded-md border bg-background px-3 text-sm outline-none transition focus:border-primary focus:ring-2 focus:ring-primary/20"
                />
              </div>
            ) : (
              <div className="space-y-2">
                <label htmlFor="organizationIdentifier" className="text-sm font-medium">
                  Organization code
                </label>
                <input
                  id="organizationIdentifier"
                  type="text"
                  required
                  value={organizationIdentifier}
                  onChange={(event) => setOrganizationIdentifier(event.target.value)}
                  placeholder="Enter the code provided by your administrator"
                  className="h-10 w-full rounded-md border bg-background px-3 text-sm outline-none transition focus:border-primary focus:ring-2 focus:ring-primary/20"
                />
                <p className="text-xs text-muted-foreground">
                  Your organization administrator can provide this code.
                </p>
              </div>
            )}

            <div className="space-y-2">
              <label htmlFor="email" className="text-sm font-medium">
                Email address
              </label>
              <input
                id="email"
                type="email"
                autoComplete="email"
                required
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                placeholder="you@company.com"
                className="h-10 w-full rounded-md border bg-background px-3 text-sm outline-none transition focus:border-primary focus:ring-2 focus:ring-primary/20"
              />
            </div>

            <div className="space-y-2">
              <label htmlFor="password" className="text-sm font-medium">
                Password
              </label>
              <input
                id="password"
                type="password"
                autoComplete="new-password"
                required
                minLength={8}
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                placeholder="At least 8 characters"
                className="h-10 w-full rounded-md border bg-background px-3 text-sm outline-none transition focus:border-primary focus:ring-2 focus:ring-primary/20"
              />
              <p className="text-xs text-muted-foreground">
                Must include uppercase, lowercase and a number.
              </p>
            </div>

            {error && (
              <div className="rounded-md border border-destructive/30 bg-destructive/5 px-3 py-2 text-sm text-destructive">
                {error}
              </div>
            )}

            <button
              type="submit"
              disabled={isSubmitting}
              className="h-10 w-full rounded-md bg-primary text-sm font-medium text-primary-foreground transition hover:bg-primary/90 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {isSubmitting
                ? "Creating account..."
                : requiresInitialSetup
                  ? "Create organization"
                  : "Create account"}
            </button>
          </form>

          <div className="mt-6 border-t pt-6 text-center text-sm text-muted-foreground">
            Already have an account?{" "}
            <Link to="/login" className="font-medium text-primary hover:underline">
              Sign in
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
