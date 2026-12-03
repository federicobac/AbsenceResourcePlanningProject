import {
    createBrowserRouter,
    type RouteObject,
    RouterProvider
} from "react-router";

import App from "@/App.tsx";
import { LoginPage } from "@/pages/LoginPage.tsx";
import { AppLayout } from "@/components/AppLayout.tsx";
import { ProtectedRoute } from "@/routing/ProtectedRoute.tsx";
import { RoleRoute } from "@/routing/RoleRoute.tsx";
import {SharedHolidayCalendar} from "@/components/SharedHolidayCalendar.tsx";

const routes: RouteObject[] = [
    {
        path: "/login",
        element: <LoginPage />
    },
    {
        path: "/",
        element: (
            <ProtectedRoute>
                <AppLayout />
            </ProtectedRoute>
        ),
        children: [
            {
                index: true,
                element: (
                    <>
                        <App />
                        <SharedHolidayCalendar />
                    </>
                )
            },
            {
                path: "holidays",
                element: (
                    <RoleRoute allowedRoles={["Employee"]}>
                        <section className="panel">
                            <h2>Holiday management</h2>
                            <p className="muted">
                                Employee functionality will be
                                implemented in FE.4.
                            </p>
                        </section>
                    </RoleRoute>
                )
            },
            {
                path: "accountant",
                element: (
                    <RoleRoute allowedRoles={["Accountant"]}>
                        <section className="panel">
                            <h2>Accountant workspace</h2>
                            <p className="muted">
                                Accountant functionality will be
                                implemented in FE.5 and FE.6.
                            </p>
                        </section>
                    </RoleRoute>
                )
            },
            {
                path: "admin",
                element: (
                    <RoleRoute allowedRoles={["Admin"]}>
                        <section className="panel">
                            <h2>Administration</h2>
                            <p className="muted">
                                Admin functionality will be
                                implemented in FE.7 and FE.8.
                            </p>
                        </section>
                    </RoleRoute>
                )
            }
        ]
    }
];

const router = createBrowserRouter(routes);

export function Routing() {
    return <RouterProvider router={router} />;
}