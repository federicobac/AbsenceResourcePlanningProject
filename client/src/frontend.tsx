/**
 * This file is the entry point for the React app, it sets up the root
 * element and renders the App component to the DOM.
 *
 * It is included in `src/index.html`.
 */

import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import {Routing} from "@/routing/Routing.tsx";
import {AuthProvider} from "@/AuthContext.tsx";
import {Toaster} from "react-hot-toast";
import "@/index.css";

const elem = document.getElementById("root")!;
const app = (
    <StrictMode>
        <Toaster position="top-right" />
        <AuthProvider>
            <Routing />
        </AuthProvider>
    </StrictMode>
);


const root = import.meta.hot
    ? (import.meta.hot.data.root ??= createRoot(elem))
    : createRoot(elem);

root.render(app);
