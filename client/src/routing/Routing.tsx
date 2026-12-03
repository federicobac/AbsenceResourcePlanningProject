import {createBrowserRouter, type RouteObject, RouterProvider} from "react-router";
import App from "@/App.tsx";
import {LoginPage} from "@/pages/LoginPage.tsx";

const routes: RouteObject[] = [
    {
        path: "/",
        element: <App />
    },
    {
        path: "/login",
        element: <LoginPage />
    }
];

const router = createBrowserRouter(routes);

export function Routing() {
    return <RouterProvider router={router} />
}