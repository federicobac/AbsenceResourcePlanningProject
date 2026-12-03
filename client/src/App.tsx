import { APITester } from "./APITester";
import "./index.css";

import logo from "./logo.svg";
import reactLogo from "./react.svg";
import {Link} from "react-router";

export function App() {
  return (
      <main className="app">
          <h1>Absence Resource Planning</h1>
          <p>Business Esbjerg</p>

          <Link to="/login">
              Log in
          </Link>
      </main>
  );
}

export default App;
