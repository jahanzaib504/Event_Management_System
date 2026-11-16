interface InputFieldProps 
extends React.InputHTMLAttributes<HTMLInputElement> {
    label: string;
    name: string;
    type?: string;
    value: string;
    error: string | null;
    placeholder?: string;
    icon?: React.ReactNode;
    handleChange?: (value: string) => void;
}
const InputField = ({ label, name, type = 'text', value, error = null, placeholder, icon, handleChange, ...props }: InputFieldProps) => {

    return (
        <div>
            <label htmlFor={name} className="mb-1 block text-[10px] font-bold normal-case text-[#625f59]">
                {label}
            </label>
            <div className="relative">
                {icon && (
                    <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-3 text-[#99958d]">
                        {icon}
                    </div>
                )}
                <input
                    type={type}
                    id={name}
                    onChange={(e) => {
                        handleChange?.(e.target.value);
                    }}
                    value={value}
                    placeholder={placeholder}
                    className={`h-[43px] w-full rounded-lg border py-2 pl-[39px] pr-3 text-sm text-ink outline-none transition focus:ring-2 ${error ? 'border-red-500 bg-red-50/30 focus:border-red-500 focus:ring-red-100' : 'border-[#e5e3dd] focus:border-violet focus:ring-violet/20'}`}
                    {...props}
                />
            </div>
            {error && <p className="mt-1 text-xs text-red-500">{error}</p>}
        </div>
    )
}
export default InputField;