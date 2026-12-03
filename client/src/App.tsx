import {Link} from "react-router";
import "./index.css";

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
