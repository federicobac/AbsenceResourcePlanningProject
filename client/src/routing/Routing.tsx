import {
    createBrowserRouter,
    type RouteObject,
    RouterProvider
} from "react-router";

import App from "@/App.tsx";
import { LoginPage } from "@/pages/LoginPage.tsx";
import { ProtectedRoute } from "@/routing/ProtectedRoute.tsx";
import { RoleRoute } from "@/routing/RoleRoute.tsx";

const routes: RouteObject[] = [
    {
        path: "/",
        element: (
            <ProtectedRoute>
                <App />
            </ProtectedRoute>
        )
    },
    {
        path: "/login",
        element: <LoginPage />
    },
    {
        path: "/holidays",
        element: (
            <RoleRoute allowedRoles={["Employee"]}>
                <h1>Employee Holiday Management</h1>
            </RoleRoute>
        )
    },
    {
        path: "/accountant",
        element: (
            <RoleRoute allowedRoles={["Accountant"]}>
                <h1>Accountant Dashboard</h1>
            </RoleRoute>
        )
    },
    {
        path: "/admin",
        element: (
            <RoleRoute allowedRoles={["Admin"]}>
                <h1>Admin Dashboard</h1>
            </RoleRoute>
        )
    }
];

const router = createBrowserRouter(routes);

export function Routing() {
    return <RouterProvider router={router} />;
}