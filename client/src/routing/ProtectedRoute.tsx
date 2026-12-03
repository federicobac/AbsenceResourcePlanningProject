import type { ReactNode } from "react";
import { Navigate } from "react-router";

import { useAuth } from "@/AuthContext.tsx";

type Props = {
    children: ReactNode;
};

export function ProtectedRoute({ children }: Props) {
    const { isAuthenticated, isLoading } = useAuth();

    if (isLoading) {
        return <p>Checking session...</p>;
    }

    if (!isAuthenticated) {
        return <Navigate to="/login" replace />;
    }

    return children;
}