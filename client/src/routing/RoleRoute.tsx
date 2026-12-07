import type { ReactNode } from "react";
import { Navigate } from "react-router";

import { useAuth } from "@/AuthContext.tsx";

type UserRole = "Employee" | "Accountant" | "Admin";

type Props = {
    children: ReactNode;
    allowedRoles: UserRole[];
};

export function RoleRoute({ children, allowedRoles }: Props) {
    const { user, isAuthenticated, isLoading } = useAuth();

    if (isLoading) {
        return <p>Checking session...</p>;
    }

    if (!isAuthenticated) {
        return <Navigate to="/login" replace />;
    }

    if (!allowedRoles.some(role => role === user?.role)) {
        return <Navigate to="/" replace />;
    }

    return children;
}