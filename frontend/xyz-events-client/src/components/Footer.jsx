import { APP_NAME } from '../utils/constants';

export default function Footer() {
  return (
    <footer className="footer">
      <div className="container">
        <span>&copy; {new Date().getFullYear()} {APP_NAME}. All rights reserved.</span>
      </div>
    </footer>
  );
}
